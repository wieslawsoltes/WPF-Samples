#nullable enable
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Windows;
using FerroUI.Host.Interop;
using LibreWPF.FerroUI;
using LibreWPF.Hosting;

namespace LibreWpfShowcaseHost;

[SupportedOSPlatform("browser")]
public static partial class BrowserEntry
{
    private static FerroWpfExternalHostSession? s_host;
    private static uint s_lastW;
    private static uint s_lastH;

    public static void Main()
    {
        // Sample startup is triggered from JS StartSample(sampleName, width, height, dpr).
    }

    [JSExport]
    public static void WriteVfsFile(string relativePath, byte[] data)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || data is null)
        {
            return;
        }

        string baseDir = Environment.CurrentDirectory;
        if (string.IsNullOrEmpty(baseDir))
        {
            baseDir = "/";
        }

        string normalized = relativePath.Replace('\\', '/').TrimStart('/');
        string fullPath = Path.Combine(baseDir, normalized);
        string? dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllBytes(fullPath, data);
    }

    [JSExport]
    public static void StartSample(string sampleName, int width, int height, double dpr)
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

            LaunchByName(sampleName);

            s_host.Resize(pw, ph, scale);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[LibreWPF ShowcaseHost] StartSample({sampleName}) failed: {ex}");
            throw new InvalidOperationException(ex.ToString());
        }
    }

    private static void SetSampleResourceAssembly(Assembly sampleAssembly)
    {
        // Each GitHub Pages sub-folder runs an isolated WASM instance dedicated to one sample.
        // Bind Application._resourceAssembly and BaseUriHelper._resourceAssembly before loading
        // the sample's Application/BAML so relative pack://application:,,,/ URIs resolve to the
        // selected sample assembly (even when ProGpuWpfSdkPortableBootstrap already initialized).
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        typeof(Application).GetField("_resourceAssembly", flags)?.SetValue(null, sampleAssembly);
        typeof(System.Windows.Navigation.BaseUriHelper).GetField("_resourceAssembly", flags)?.SetValue(null, sampleAssembly);
    }

    private static void RunStandardApp<TApp>(Action<TApp> initializeComponent) where TApp : Application, new()
    {
        SetSampleResourceAssembly(typeof(TApp).Assembly);
        var app = new TApp();
        initializeComponent(app);
        app.Run();
    }

    private static void LaunchByName(string sampleName)
    {
        switch (sampleName)
        {
            case "CalculatorDemo":
                RunStandardApp<global::CalculatorDemo.App>(static a => a.InitializeComponent());
                break;
            case "ConcentricRingsDemo":
                RunStandardApp<global::ConcentricRingsDemo.App>(static a => a.InitializeComponent());
                break;
            case "CubeAnimationDemo":
                RunStandardApp<global::CubeAnimationDemo.App>(static a => a.InitializeComponent());
                break;
            case "CustomComboBox":
                RunStandardApp<global::CustomComboBox.App>(static a => a.InitializeComponent());
                break;
            case "DataBindingDemo":
                RunStandardApp<global::DataBindingDemo.App>(static a => a.InitializeComponent());
                break;
            case "DropShadow":
                RunStandardApp<global::DropShadow.App>(static a => a.InitializeComponent());
                break;
            case "EditingExaminerDemo":
                RunStandardApp<global::EditingExaminerDemo.App>(static a => a.InitializeComponent());
                break;
            case "ExpenseIt":
                RunStandardApp<global::ExpenseItDemo.App>(static a => a.InitializeComponent());
                break;
            case "FontDialog":
                RunStandardApp<global::FontDialog.App>(static a => a.InitializeComponent());
                break;
            case "GeometryDesignerDemo":
                RunStandardApp<global::GeometryDesignerDemo.App>(static a => a.InitializeComponent());
                break;
            case "GraphingCalculatorDemo":
                RunStandardApp<global::GraphingCalculatorDemo.App>(static a => a.InitializeComponent());
                break;
            case "HexSphereDemo":
                RunStandardApp<global::HexSphereDemo.App>(static a => a.InitializeComponent());
                break;
            case "HtmlToXamlDemo":
                RunStandardApp<global::HtmlToXamlDemo.App>(static a => a.InitializeComponent());
                break;
            case "LayoutTransitionsDemo":
                RunStandardApp<global::LayoutTransitionsDemo.App>(static a => a.InitializeComponent());
                break;
            case "ParticlesDemo":
                RunStandardApp<global::ParticlesDemo.App>(static a => a.InitializeComponent());
                break;
            case "PhotoFlipperDemo":
                RunStandardApp<global::PhotoFlipperDemo.App>(static a => a.InitializeComponent());
                break;
            case "PhotoStoreDemo":
                RunStandardApp<global::PhotoStoreDemo.App>(static a => a.InitializeComponent());
                break;
            case "PhotoViewerDemo":
                RunStandardApp<global::PhotoViewerDemo.App>(static a => a.InitializeComponent());
                break;
            case "SlidePuzzleDemo":
                RunStandardApp<global::SlidePuzzleDemo.App>(static a => a.InitializeComponent());
                break;
            case "StickyNotesDemo":
                RunStandardApp<global::StickyNotesDemo.App>(static a => a.InitializeComponent());
                break;
            case "VideoViewerDemo":
                RunStandardApp<global::VideoViewerDemo.App>(static a => a.InitializeComponent());
                break;
            case "WPFGallery":
                SetSampleResourceAssembly(typeof(global::WPFGallery.App).Assembly);
                global::WPFGallery.App.Main();
                break;
            default:
                throw new ArgumentException($"Unknown WPF sample '{sampleName}'.", nameof(sampleName));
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
