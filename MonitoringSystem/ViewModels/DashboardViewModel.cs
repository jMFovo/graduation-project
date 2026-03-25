using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using System.Collections.ObjectModel;

namespace MonitoringSystem.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly ISettingsService _settingsService;
    private readonly IModbusService _modbusService;
    private readonly ILocalDatabaseService _databaseService;
    private readonly INotificationService _notificationService;
    private readonly UserSession _session;

    private readonly Dictionary<int, DateTime> _lastAlarmNotifyTimes = [];
    private readonly Dictionary<int, DateTime> _alarmMuteUntilTimes = [];
    private readonly HashSet<int> _warningNotifiedPoints = [];
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    private string connectionStatus = "未连接";

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public ObservableCollection<TelemetrySnapshot> RealtimeItems { get; } = [];

    public DashboardViewModel(
        ISettingsService settingsService,
        IModbusService modbusService,
        ILocalDatabaseService databaseService,
        INotificationService notificationService,
        UserSession session)
    {
        _settingsService = settingsService;
        _modbusService = modbusService;
        _databaseService = databaseService;
        _notificationService = notificationService;
        _session = session;
        Title = "实时监控";
    }

    [RelayCommand]
    private async Task StartAsync()
    {
        if (_cts is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _lastAlarmNotifyTimes.Clear();
        _alarmMuteUntilTimes.Clear();
        _warningNotifiedPoints.Clear();

        var settings = _settingsService.Load();
        var connected = await _modbusService.ConnectAsync(settings, _cts.Token);
        if (!connected)
        {
            ConnectionStatus = "连接失败";
            ErrorMessage = _modbusService.LastError ?? $"无法连接到 {settings.ModbusIp}:{settings.ModbusPort}。";
            _cts.Cancel();
            _cts = null;
            return;
        }

        ErrorMessage = string.Empty;
        ConnectionStatus = $"已连接: {settings.ModbusIp}:{settings.ModbusPort}";

        _ = Task.Run(async () => await PollLoopAsync(settings.PollingSeconds, settings.AlarmIntervalSeconds, _cts.Token));
    }

    [RelayCommand]
    private Task StopAsync()
    {
        _cts?.Cancel();
        _cts = null;
        _modbusService.Disconnect();
        ConnectionStatus = "已停止";
        ErrorMessage = string.Empty;
        return Task.CompletedTask;
    }

    private async Task PollLoopAsync(int intervalSeconds, int alarmIntervalSeconds, CancellationToken cancellationToken)
    {
        try
        {
            var points = await _databaseService.GetPointsAsync();
            var notifyInterval = TimeSpan.FromSeconds(Math.Max(10, alarmIntervalSeconds));

            while (!cancellationToken.IsCancellationRequested)
            {
                foreach (var point in points)
                {
                    try
                    {
                        var threshold = await _databaseService.GetThresholdAsync(point.Id);
                        var snapshot = await _modbusService.ReadSnapshotAsync(point, threshold, cancellationToken);
                        await _modbusService.WriteActuatorsAsync(snapshot, cancellationToken);
                        ApplyAlarmUiState(snapshot);

                        await _databaseService.AddReadingAsync(new SensorReading
                        {
                            PointId = snapshot.PointId,
                            PointName = snapshot.PointName,
                            Timestamp = snapshot.Timestamp,
                            Temperature = snapshot.Temperature,
                            Humidity = snapshot.Humidity,
                            AlarmLevel = snapshot.AlarmLevel,
                            Synced = false
                        });

                        MainThread.BeginInvokeOnMainThread(() => UpsertSnapshot(snapshot));

                        if (snapshot.AlarmLevel == AlarmLevel.Warning && ShouldNotifyWarning(snapshot.PointId))
                        {
                            await _notificationService.NotifyAsync("预警", $"{snapshot.PointName} 温湿度预警");
                        }

                        if (snapshot.AlarmLevel == AlarmLevel.Alarm && ShouldNotifyAlarm(snapshot.PointId, snapshot.Timestamp, notifyInterval))
                        {
                            await _notificationService.NotifyAsync("报警", $"{snapshot.PointName} 温湿度报警");
                        }
                    }
                    catch (Exception ex)
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            ErrorMessage = $"读取点位“{point.Name}”失败：{_modbusService.LastError ?? ex.Message}";
                        });
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), cancellationToken);
            }
        }
        catch (TaskCanceledException)
        {
        }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ConnectionStatus = "监控已中断";
                ErrorMessage = _modbusService.LastError ?? ex.Message;
            });

            _modbusService.Disconnect();
            _cts = null;
        }
    }

    private bool ShouldNotifyAlarm(int pointId, DateTime now, TimeSpan notifyInterval)
    {
        if (_alarmMuteUntilTimes.TryGetValue(pointId, out var muteUntil) && now < muteUntil)
        {
            return false;
        }

        if (!_lastAlarmNotifyTimes.TryGetValue(pointId, out var lastTime))
        {
            _lastAlarmNotifyTimes[pointId] = now;
            return true;
        }

        if (now - lastTime < notifyInterval)
        {
            return false;
        }

        _lastAlarmNotifyTimes[pointId] = now;
        return true;
    }

    private bool ShouldNotifyWarning(int pointId)
    {
        if (_warningNotifiedPoints.Contains(pointId))
        {
            return false;
        }

        _warningNotifiedPoints.Add(pointId);
        return true;
    }

    [RelayCommand]
    private async Task HandleAlarmAsync(TelemetrySnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return;
        }

        var muteUntil = DateTime.Now.AddMinutes(30);
        _alarmMuteUntilTimes[snapshot.PointId] = muteUntil;
        var handledBy = string.IsNullOrWhiteSpace(_session.Username) ? "未知用户" : _session.Username;
        await _databaseService.MarkLatestAlarmHandledAsync(snapshot.PointId, handledBy, DateTime.Now);

        var current = RealtimeItems.FirstOrDefault(x => x.PointId == snapshot.PointId);
        if (current is not null)
        {
            current.IsNotificationPaused = true;
            current.NotificationPauseText = $"已处理，通知暂停至 {muteUntil:HH:mm}";
            current.CanHandleAlarm = current.AlarmLevel == AlarmLevel.Alarm;

            var index = RealtimeItems.IndexOf(current);
            RealtimeItems[index] = current;
        }

        await _databaseService.AddAuditLogAsync(new AuditLog
        {
            Timestamp = DateTime.Now,
            Username = handledBy,
            Action = "MuteAlarm",
            Detail = $"PointId={snapshot.PointId};HandledBy={handledBy};Until={muteUntil:yyyy-MM-dd HH:mm:ss}"
        });
    }

    private void ApplyAlarmUiState(TelemetrySnapshot snapshot)
    {
        if (snapshot.AlarmLevel == AlarmLevel.Normal)
        {
            _alarmMuteUntilTimes.Remove(snapshot.PointId);
            _warningNotifiedPoints.Remove(snapshot.PointId);
            snapshot.CanHandleAlarm = false;
            snapshot.IsNotificationPaused = false;
            snapshot.NotificationPauseText = string.Empty;
            return;
        }

        snapshot.CanHandleAlarm = snapshot.AlarmLevel == AlarmLevel.Alarm;

        if (snapshot.AlarmLevel == AlarmLevel.Alarm)
        {
            _warningNotifiedPoints.Remove(snapshot.PointId);
        }

        if (_alarmMuteUntilTimes.TryGetValue(snapshot.PointId, out var muteUntil))
        {
            if (snapshot.Timestamp < muteUntil)
            {
                snapshot.IsNotificationPaused = true;
                snapshot.NotificationPauseText = $"已处理，通知暂停至 {muteUntil:HH:mm}";
                return;
            }

            _alarmMuteUntilTimes.Remove(snapshot.PointId);
        }

        snapshot.IsNotificationPaused = false;
        snapshot.NotificationPauseText = string.Empty;
    }

    private void UpsertSnapshot(TelemetrySnapshot snapshot)
    {
        var current = RealtimeItems.FirstOrDefault(x => x.PointId == snapshot.PointId);
        if (current is null)
        {
            RealtimeItems.Insert(0, snapshot);
            return;
        }

        var index = RealtimeItems.IndexOf(current);
        RealtimeItems[index] = snapshot;
    }
}
