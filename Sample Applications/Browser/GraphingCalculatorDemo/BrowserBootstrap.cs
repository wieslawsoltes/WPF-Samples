namespace LibreWpfSampleBrowser;

public static partial class BrowserEntry
{
    static partial void StartSampleApplication()
    {
        var app = new global::GraphingCalculatorDemo.App();
        app.InitializeComponent();
        app.Run();
    }
}
