using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using System.Collections.ObjectModel;

namespace MonitoringSystem.ViewModels;

// 系统设置页 ViewModel，维护通信参数和监控节奏配置。
public partial class SettingsViewModel : BaseViewModel
{
    private readonly ISettingsService _settingsService;
    private readonly UserSession _session;
    private readonly ILocalDatabaseService _databaseService;

    [ObservableProperty]
    private string modbusIp = "127.0.0.1";

    [ObservableProperty]
    private int modbusPort = 502;

    [ObservableProperty]
    private int station = 1;

    [ObservableProperty]
    private int pollingSeconds = 2;

    [ObservableProperty]
    private int alarmIntervalSeconds = 60;

    [ObservableProperty]
    private string info = string.Empty;

    [ObservableProperty]
    private bool isAdmin;

    [ObservableProperty]
    private MonitoringPoint? selectedPoint;

    public ObservableCollection<MonitoringPoint> Points { get; } = [];

    public SettingsViewModel(ISettingsService settingsService, UserSession session, ILocalDatabaseService databaseService)
    {
        _settingsService = settingsService;
        _session = session;
        _databaseService = databaseService;
        Title = "系统设置";
    }

    partial void OnIsAdminChanged(bool value)
    {
        SaveCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        // 从本地偏好设置恢复上次保存的通信参数。
        var settings = _settingsService.Load();
        ModbusIp = settings.ModbusIp;
        ModbusPort = settings.ModbusPort;
        Station = settings.Station;
        PollingSeconds = settings.PollingSeconds;
        AlarmIntervalSeconds = settings.AlarmIntervalSeconds;
        IsAdmin = _session.Role == UserRole.Admin;

        var points = await _databaseService.GetPointsAsync();
        Points.Clear();
        foreach (var point in points)
        {
            Points.Add(point);
        }

        SelectedPoint = points.FirstOrDefault(x => x.Id == settings.SelectedPointId) ?? points.FirstOrDefault();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        // 报警提醒间隔至少保留 10 秒，避免误配置导致通知轰炸。
        var settings = new AppSettings
        {
            ModbusIp = ModbusIp.Trim(),
            ModbusPort = ModbusPort,
            Station = (byte)Station,
            PollingSeconds = PollingSeconds,
            AlarmIntervalSeconds = Math.Max(10, AlarmIntervalSeconds),
            SelectedPointId = SelectedPoint?.Id ?? 0
        };

        _settingsService.Save(settings);
        Info = "设置已保存";

        await _databaseService.AddAuditLogAsync(new AuditLog
        {
            Timestamp = DateTime.Now,
            UserId = _session.UserId > 0 ? _session.UserId : null,
            Username = _session.Username,
            Action = "SaveSettings",
            Detail = $"IP={settings.ModbusIp};Port={settings.ModbusPort};Station={settings.Station};Poll={settings.PollingSeconds};AlarmInterval={settings.AlarmIntervalSeconds};PointId={settings.SelectedPointId}"
        });
    }

    private bool CanSave()
    {
        return IsAdmin;
    }
}
