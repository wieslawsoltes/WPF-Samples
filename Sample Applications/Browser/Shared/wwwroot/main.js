import { attachFerroWpfCanvas } from './ferro-wpf-browser.mjs';
import { ProGpuWebGpuBridge } from './progpu-webgpu-bridge.mjs';

const overlay = document.getElementById('loading-overlay');
const loaderTitle = document.getElementById('loader-title');
const sampleBadge = document.getElementById('sample-badge');

const frameworkMeta = document.querySelector('meta[name="librewpf-framework-base"]');
const sampleMeta = document.querySelector('meta[name="librewpf-sample"]');
const assetsMeta = document.querySelector('meta[name="librewpf-assets-base"]');
const rawDotnetUrl = frameworkMeta?.getAttribute('content') || './_framework/dotnet.js';
const dotnetUrl = new URL(rawDotnetUrl, window.location.href).href;
const assetsBase = assetsMeta?.getAttribute('content') || '../_assets';

const querySample = new URLSearchParams(window.location.search).get('sample');
const folderName =
  querySample ||
  sampleMeta?.getAttribute('content') ||
  decodeURIComponent(window.location.pathname.replace(/\/+$/, '').split('/').pop() || 'LibreWPF Sample');

const MEDIA_SAMPLES = new Set([
  'PhotoViewerDemo',
  'PhotoStoreDemo',
  'VideoViewerDemo',
  'SlidePuzzleDemo',
]);

if (folderName && folderName !== 'index.html') {
  document.title = `${folderName} — LibreWPF FerroUI + ProGPU (WASM AOT)`;
  if (loaderTitle) loaderTitle.textContent = `Loading ${folderName}…`;
  if (sampleBadge) sampleBadge.textContent = `${folderName} · ProGPU`;
}

async function prefetchSampleMedia(sampleName) {
  if (!MEDIA_SAMPLES.has(sampleName)) return [];
  try {
    const manifestUrl = new URL(`${assetsBase}/manifest.json`, window.location.href);
    const resp = await fetch(manifestUrl);
    if (!resp.ok) return [];
    const manifest = await resp.json();
    const entries = manifest[sampleName];
    if (!Array.isArray(entries) || entries.length === 0) return [];
    const loaded = await Promise.all(
      entries.map(async (entry) => {
        const assetUrl = new URL(`${assetsBase}/${entry.url}`, window.location.href);
        const r = await fetch(assetUrl);
        if (!r.ok) return null;
        const buf = await r.arrayBuffer();
        return { vfsPath: entry.vfsPath, bytes: new Uint8Array(buf) };
      })
    );
    return loaded.filter(Boolean);
  } catch (err) {
    console.warn('[LibreWPF Browser] Lazy media prefetch failed:', err);
    return [];
  }
}

try {
  const canvas = document.getElementById('ferro-wpf-canvas');
  const dpr = Math.min(Math.max(window.devicePixelRatio || 1, 1), 2);
  const rect = canvas.getBoundingClientRect();
  const initW = Math.max(1, Math.round((rect.width || window.innerWidth || 1024) * dpr));
  const initH = Math.max(1, Math.round((rect.height || window.innerHeight || 720) * dpr));
  canvas.width = initW;
  canvas.height = initH;

  // Initialize ProGPU WebGPU / WebGL2 bridge, fetch .NET WASM runtime, and (for media samples)
  // fetch only this sample's assets IN PARALLEL for minimal cold-load latency.
  const bridge = ProGpuWebGpuBridge.get();
  globalThis.__ferrouiProGpuBridge = bridge;
  bridge.registerCanvas(1, canvas);

  const [gpuReady, dotnetModule, prefetchedMedia] = await Promise.all([
    bridge.ensureInitialized(),
    import(dotnetUrl),
    prefetchSampleMedia(folderName),
  ]);

  const { dotnet } = dotnetModule;
  const { getAssemblyExports, getConfig, runMain, INTERNAL } = await dotnet
    .withRuntimeOptions([
      '--jiterpreter-traces-enabled=false',
      '--jiterpreter-interp-entry-enabled=false',
      '--jiterpreter-jit-call-enabled=false',
    ])
    .create();
  try { INTERNAL?.jiterpreter_apply_options?.({ enableTraces: false, enableInterpEntry: false, enableJitCall: false }); } catch {}

  window.__dumpAotProfile = () => {
    try {
      INTERNAL?.aot_profile_data?.();
      return window.INTERNAL?.aot_profile_data || INTERNAL?.aot_profile_data || null;
    } catch {
      return null;
    }
  };
  window.__dotnetInternal = INTERNAL;

  const config = getConfig();
  await runMain(config.mainAssemblyName, []);
  const exports = await getAssemblyExports(config.mainAssemblyName);
  const isSharedHost = Boolean(exports.LibreWpfShowcaseHost?.BrowserEntry);
  const host = isSharedHost
    ? exports.LibreWpfShowcaseHost.BrowserEntry
    : exports.LibreWpfSampleBrowser.BrowserEntry;

  if (isSharedHost && prefetchedMedia.length > 0 && typeof host.WriteVfsFile === 'function') {
    for (const item of prefetchedMedia) {
      host.WriteVfsFile(item.vfsPath, item.bytes);
    }
  }

  const backendKind = gpuReady ? bridge.getBackendKind() : 'none';
  const useProGpu = gpuReady && backendKind !== 'none';
  window.__librewpfBackend = useProGpu ? `progpu-${backendKind}` : 'vello-cpu';
  if (sampleBadge && folderName && folderName !== 'index.html') {
    const label = backendKind === 'webgpu' ? 'ProGPU WebGPU' : backendKind === 'webgl2' ? 'ProGPU WebGL2' : 'ProGPU';
    sampleBadge.textContent = `${folderName} · ${label}`;
  }

  if (isSharedHost) {
    host.StartSample(folderName, initW, initH, dpr);
  } else {
    host.Start(initW, initH, dpr);
  }

  let firstFramePainted = false;
  attachFerroWpfCanvas('ferro-wpf-canvas', {
    directGpu: useProGpu,
    onResize(w, h, scale) {
      host.Resize(w, h, scale);
    },
    onFrame(ts) {
      if (useProGpu && typeof host.StepFrame === 'function') {
        const presented = host.StepFrame(ts);
        if (!firstFramePainted && (presented || bridge.packetsSubmitted > 0)) {
          firstFramePainted = true;
          window.__librewpfReady = true;
          if (overlay) overlay.classList.add('hidden');
        }
        return null;
      }
      const bytes = host.StepAndReadFrame(ts);
      if (!firstFramePainted && bytes && bytes.length >= 4) {
        firstFramePainted = true;
        window.__librewpfReady = true;
        if (overlay) overlay.classList.add('hidden');
      }
      return bytes;
    },
    getFrameWidth() {
      return host.GetFrameWidth();
    },
    getFrameHeight() {
      return host.GetFrameHeight();
    },
    onPointerMove(x, y, mods) {
      host.OnPointerMove(x, y, mods);
    },
    onPointerButton(x, y, button, pressed, mods) {
      host.OnPointerButton(x, y, button, pressed, mods);
    },
    onTouch(x, y, phase, pointerId, mods) {
      host.OnTouch(x, y, phase, pointerId, mods);
    },
    onWheel(x, y, dx, dy, mods) {
      host.OnWheel(x, y, dx, dy, mods);
    },
    onKey(keyCode, pressed, mods) {
      host.OnKey(keyCode, pressed, mods);
    },
    onText(text) {
      host.OnText(text);
    },
  });
} catch (err) {
  console.error('[LibreWPF Browser]', err);
  window.__librewpfError = String(err?.stack || err);
  if (loaderTitle) {
    loaderTitle.textContent = `Error starting sample: ${err?.message || err}`;
  }
}
