using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Maui;
using Microsoft.Extensions.Logging;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using MonitoringSystem.ViewModels;
using MonitoringSystem.Views;
using SkiaSharp;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace MonitoringSystem;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        var chartTypeface = LoadChartTypeface();

        builder
            .UseMauiApp<App>()
            .UseSkiaSharp()
            .UseLiveCharts(config =>
            {
                if (chartTypeface is not null)
                {
                    config.HasGlobalSKTypeface(chartTypeface);
                }
            })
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

        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<HistoryViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<AdminViewModel>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<AdminPage>();
        builder.Services.AddTransient<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static SKTypeface? LoadChartTypeface()
    {
        try
        {
            using var stream = FileSystem.OpenAppPackageFileAsync("msyh.ttc").GetAwaiter().GetResult();
            return SKTypeface.FromStream(stream);
        }
        catch
        {
            return null;
        }
    }
}
