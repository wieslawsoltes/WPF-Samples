namespace LibreWpfSampleBrowser;

public static partial class BrowserEntry
{
    static partial void StartSampleApplication()
    {
        var app = new global::CubeAnimationDemo.App();
        app.InitializeComponent();
        app.Run();
    }
}
