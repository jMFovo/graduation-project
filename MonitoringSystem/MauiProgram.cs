using Microsoft.Extensions.Logging;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using MonitoringSystem.ViewModels;
using MonitoringSystem.Views;

namespace MonitoringSystem;

// 注册应用所需的页面、ViewModel 与服务，是整个项目的依赖注入入口。
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<UserSession>();

        builder.Services.AddSingleton<IAuthService, AuthService>();
        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<ILocalDatabaseService, LocalDatabaseService>();
        builder.Services.AddSingleton<IAlarmService, AlarmService>();
        builder.Services.AddSingleton<IModbusService, ModbusService>();
        builder.Services.AddSingleton<INotificationService, NotificationService>();
#if ANDROID
        builder.Services.AddSingleton<IMonitoringForegroundService, AndroidMonitoringForegroundService>();
#else
        builder.Services.AddSingleton<IMonitoringForegroundService, MonitoringForegroundService>();
#endif

        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<HistoryViewModel>();
        builder.Services.AddTransient<TrendAnalysisViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<AdminViewModel>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<TrendAnalysisPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<AdminPage>();
        builder.Services.AddTransient<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}


