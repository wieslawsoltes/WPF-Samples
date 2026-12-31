#nullable enable
using System;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using FerroUI.Host.Interop;
using LibreWPF.FerroUI;
using LibreWPF.Hosting;

namespace LibreWpfSampleBrowser;

[SupportedOSPlatform("browser")]
public static partial class BrowserEntry
{
    private static FerroWpfExternalHostSession? s_host;
    private static uint s_lastW;
    private static uint s_lastH;

    public static void Main()
    {
        // Initialization is triggered from JS Start(width, height, dpr) once the canvas is sized.
    }

    static partial void StartSampleApplication();

    [JSExport]
    public static void Start(int width, int height, double dpr)
    {
        try
        {
            s_host = FerroWpfExternalHostSession.AttachOrCreate(
                LibreWpfWindowBackendKind.Headless,
                LibreWpfRenderBackendKind.ProGpu);

            uint pw = (uint)Math.Max(1, width);
            uint ph = (uint)Math.Max(1, height);
            float scale = double.IsFinite(dpr) && dpr is > 0.25 and <= 4.0 ? (float)dpr : 1f;
            s_host.AttachSurface(
                FerroHostRawWindowKind.WebCanvas,
                FerroHostRawDisplayKind.Web,
                windowPtr: 1UL,
                displayPtr: 0UL,
                physicalWidth: pw,
                physicalHeight: ph,
                scaleFactor: scale);

            StartSampleApplication();

            s_host.Resize(pw, ph, scale);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[LibreWPF BrowserEntry.Start] " + ex);
            throw new InvalidOperationException(ex.ToString());
        }
    }

    [JSExport]
    public static void Resize(int width, int height, double dpr)
    {
        float scale = double.IsFinite(dpr) && dpr is > 0.25 and <= 4.0 ? (float)dpr : 1f;
        s_host?.Resize((uint)Math.Max(1, width), (uint)Math.Max(1, height), scale);
    }

    [JSExport]
    public static bool StepFrame(double timestampMs)
    {
        if (s_host is null) return false;
        s_host.StepFrame(timestampMs / 1000.0);
        return s_host.LastStepPresentedFrame;
    }

    [JSExport]
    public static byte[] StepAndReadFrame(double timestampMs)
    {
        if (s_host is null) return Array.Empty<byte>();
        s_host.StepFrame(timestampMs / 1000.0);
        if (!s_host.LastStepPresentedFrame) return Array.Empty<byte>();
        return s_host.ReadFrameRgba(out s_lastW, out s_lastH, out _);
    }

    [JSExport]
    public static int GetFrameWidth() => (int)s_lastW;

    [JSExport]
    public static int GetFrameHeight() => (int)s_lastH;

    [JSExport]
    public static void OnPointerMove(double x, double y, int mods)
        => s_host?.InjectPointerMove((float)x, (float)y, (uint)mods);

    [JSExport]
    public static void OnPointerButton(double x, double y, int button, bool pressed, int mods)
        => s_host?.InjectPointerButton((float)x, (float)y, button, pressed, (uint)mods);

    [JSExport]
    public static void OnTouch(double x, double y, int phase, double pointerId, int mods)
        => s_host?.InjectTouch((float)x, (float)y, (uint)phase, (ulong)Math.Max(1, (long)pointerId), (uint)mods);

    [JSExport]
    public static void OnWheel(double x, double y, double dx, double dy, int mods)
        => s_host?.InjectPointerWheel((float)x, (float)y, (float)dx, (float)dy, (uint)mods);

    [JSExport]
    public static void OnKey(int keyCode, bool pressed, int mods)
        => s_host?.InjectKey(keyCode, pressed, (uint)mods);

    [JSExport]
    public static void OnText(string text)
        => s_host?.InjectText(text);
}
