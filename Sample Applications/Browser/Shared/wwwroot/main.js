import { attachFerroWpfCanvas } from './ferro-wpf-browser.mjs';

const overlay = document.getElementById('loading-overlay');
const loaderTitle = document.getElementById('loader-title');
const sampleBadge = document.getElementById('sample-badge');

const frameworkMeta = document.querySelector('meta[name="librewpf-framework-base"]');
const sampleMeta = document.querySelector('meta[name="librewpf-sample"]');
const dotnetUrl = frameworkMeta?.getAttribute('content') || './_framework/dotnet.js';

const folderName =
  sampleMeta?.getAttribute('content') ||
  decodeURIComponent(window.location.pathname.replace(/\/+$/, '').split('/').pop() || 'LibreWPF Sample');

if (folderName && folderName !== 'index.html') {
  document.title = `${folderName} — LibreWPF FerroUI (WASM AOT)`;
  if (loaderTitle) loaderTitle.textContent = `Loading ${folderName}…`;
  if (sampleBadge) sampleBadge.textContent = `${folderName} · WASM AOT`;
}

try {
  const { dotnet } = await import(dotnetUrl);
  const { getAssemblyExports, getConfig, runMain, INTERNAL } = await dotnet
    .withRuntimeOptions([
      '--jiterpreter-traces-enabled=false',
      '--jiterpreter-interp-entry-enabled=false',
      '--jiterpreter-jit-call-enabled=false',
    ])
    .create();
  try { INTERNAL?.jiterpreter_apply_options?.({ enableTraces: false, enableInterpEntry: false, enableJitCall: false }); } catch {}

  const config = getConfig();
  await runMain(config.mainAssemblyName, []);
  const exports = await getAssemblyExports(config.mainAssemblyName);
  const isSharedHost = Boolean(exports.LibreWpfShowcaseHost?.BrowserEntry);
  const host = isSharedHost
    ? exports.LibreWpfShowcaseHost.BrowserEntry
    : exports.LibreWpfSampleBrowser.BrowserEntry;

  const canvas = document.getElementById('ferro-wpf-canvas');
  const dpr = Math.min(Math.max(window.devicePixelRatio || 1, 1), 2);
  const rect = canvas.getBoundingClientRect();
  const initW = Math.max(1, Math.round((rect.width || window.innerWidth || 1024) * dpr));
  const initH = Math.max(1, Math.round((rect.height || window.innerHeight || 720) * dpr));

  if (isSharedHost) {
    host.StartSample(folderName, initW, initH, dpr);
  } else {
    host.Start(initW, initH, dpr);
  }

  let firstFramePainted = false;
  attachFerroWpfCanvas('ferro-wpf-canvas', {
    onResize(w, h, scale) {
      host.Resize(w, h, scale);
    },
    onFrame(ts) {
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
