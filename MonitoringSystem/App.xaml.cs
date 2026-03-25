using MonitoringSystem.Services;
using MonitoringSystem.Views;

namespace MonitoringSystem;

public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILocalDatabaseService _databaseService;

    public App(IServiceProvider serviceProvider, ILocalDatabaseService databaseService)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        _databaseService = databaseService;
        MainPage = _serviceProvider.GetRequiredService<LoginPage>();
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await _databaseService.InitializeAsync();
        await _databaseService.EnsureSeedDataAsync();
    }

    public Task ShowShellAsync()
    {
        MainPage = _serviceProvider.GetRequiredService<AppShell>();
        return Task.CompletedTask;
    }

    public Task ShowLoginAsync()
    {
        MainPage = _serviceProvider.GetRequiredService<LoginPage>();
        return Task.CompletedTask;
    }
}
