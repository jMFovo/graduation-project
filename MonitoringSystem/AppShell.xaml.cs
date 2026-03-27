namespace MonitoringSystem;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(Views.TrendAnalysisPage), typeof(Views.TrendAnalysisPage));
    }
}
