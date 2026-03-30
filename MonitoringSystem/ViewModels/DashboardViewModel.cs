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
    private readonly HashSet<int> _clearedAlarmPoints = [];
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    private string connectionStatus = "未连接";

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private int totalPointCount;

    [ObservableProperty]
    private int onlinePointCount;

    [ObservableProperty]
    private int offlinePointCount;

    [ObservableProperty]
    private int normalPointCount;

    [ObservableProperty]
    private int warningPointCount;

    [ObservableProperty]
    private int alarmPointCount;

    [ObservableProperty]
    private string currentDutyInfo = "当前无值班安排";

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
        _clearedAlarmPoints.Clear();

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

        MainThread.BeginInvokeOnMainThread(() =>
        {
            for (var i = 0; i < RealtimeItems.Count; i++)
            {
                var item = RealtimeItems[i];
                item.IsOnline = false;
                item.ErrorText = "监控已停止";
                item.NotificationPauseText = string.Empty;
                item.IsNotificationPaused = false;
                RealtimeItems[i] = item;
            }

            RefreshOverview();
        });

        return Task.CompletedTask;
    }

    private async Task PollLoopAsync(int intervalSeconds, int alarmIntervalSeconds, CancellationToken cancellationToken)
    {
        try
        {
            var notifyInterval = TimeSpan.FromSeconds(Math.Max(10, alarmIntervalSeconds));

            while (!cancellationToken.IsCancellationRequested)
            {
                var points = await _databaseService.GetPointsAsync();
                var weeklyAlarmCounts = await _databaseService.GetAlarmCountByPointAsync(DateTime.Now.AddDays(-7), DateTime.Now);
                var currentDuty = await _databaseService.GetCurrentDutyScheduleAsync(DateTime.Now);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    CurrentDutyInfo = currentDuty is null
                        ? "当前无值班安排"
                        : $"当前值班：{currentDuty.Username}（{currentDuty.ShiftName}）";
                });

                foreach (var point in points)
                {
                    try
                    {
                        var threshold = await _databaseService.GetThresholdAsync(point.Id);
                        var snapshot = await _modbusService.ReadSnapshotAsync(point, threshold, cancellationToken);
                        snapshot.IsOnline = true;
                        snapshot.LastSeenAt = snapshot.Timestamp;
                        snapshot.ErrorText = string.Empty;
                        snapshot.WeeklyAlarmCount = weeklyAlarmCounts.GetValueOrDefault(point.Id);

                        AlarmRecord? activeAlarmRecord = null;
                        if (snapshot.AlarmLevel == AlarmLevel.Alarm)
                        {
                            activeAlarmRecord = await _databaseService.UpsertActiveAlarmAsync(
                                point.Id,
                                point.Name,
                                snapshot.Timestamp,
                                snapshot.Temperature,
                                snapshot.Humidity);

                            if (activeAlarmRecord is not null && string.IsNullOrWhiteSpace(activeAlarmRecord.AssignedUsername) && currentDuty is not null)
                            {
                                var responseDeadline = snapshot.Timestamp.AddMinutes(10);
                                var resolveDeadline = snapshot.Timestamp.AddMinutes(30);
                                await _databaseService.AssignActiveAlarmAsync(
                                    point.Id,
                                    currentDuty.UserId,
                                    currentDuty.Username,
                                    snapshot.Timestamp,
                                    responseDeadline,
                                    resolveDeadline);

                                activeAlarmRecord = await _databaseService.GetActiveAlarmAsync(point.Id);
                            }

                            if (activeAlarmRecord is not null)
                            {
                                snapshot.AlarmRecordStatus = activeAlarmRecord.Status;
                                snapshot.AssignedDutyUserName = activeAlarmRecord.AssignedUsername;
                                snapshot.ResponseDeadline = activeAlarmRecord.ResponseDeadline;
                                snapshot.ResolveDeadline = activeAlarmRecord.ResolveDeadline;
                                snapshot.DutyShiftName = currentDuty?.ShiftName ?? string.Empty;
                            }
                        }
                        else
                        {
                            await RecoverIfNeededAsync(point.Id, snapshot.Timestamp);
                            snapshot.AlarmRecordStatus = AlarmRecordStatus.None;
                            snapshot.AssignedDutyUserName = string.Empty;
                            snapshot.ResponseDeadline = null;
                            snapshot.ResolveDeadline = null;
                            snapshot.DutyShiftName = string.Empty;
                        }

                        ApplyAlarmUiState(snapshot);
                        await _modbusService.WriteActuatorsAsync(snapshot, cancellationToken);

                        await _databaseService.AddReadingAsync(new SensorReading
                        {
                            PointId = snapshot.PointId,
                            PointName = snapshot.PointName,
                            Timestamp = snapshot.Timestamp,
                            Temperature = snapshot.Temperature,
                            Humidity = snapshot.Humidity,
                            AlarmLevel = snapshot.AlarmLevel,
                            AlarmRecordId = activeAlarmRecord?.Id,
                            AlarmRecordStatus = snapshot.AlarmRecordStatus,
                            HandledBy = activeAlarmRecord?.ConfirmedBy ?? string.Empty,
                            HandledAt = activeAlarmRecord?.ConfirmedAt,
                            ClearedBy = activeAlarmRecord?.ClearedBy ?? string.Empty,
                            ClearedAt = activeAlarmRecord?.ClearedAt,
                            RecoveredAt = activeAlarmRecord?.RecoveredAt,
                            Synced = false
                        });

                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            UpsertSnapshot(snapshot);
                            RefreshOverview(points.Count);
                        });

                        if (snapshot.AlarmLevel == AlarmLevel.Warning && ShouldNotifyWarning(snapshot.PointId))
                        {
                            await _notificationService.NotifyAsync("预警", $"{snapshot.PointName} 温湿度进入预警范围，请及时关注。");
                        }

                        if (snapshot.AlarmLevel == AlarmLevel.Alarm &&
                            ShouldNotifyAlarm(snapshot.PointId, snapshot.Timestamp, notifyInterval))
                        {
                            var assignedTo = string.IsNullOrWhiteSpace(snapshot.AssignedDutyUserName)
                                ? "当前未分派责任人"
                                : $"责任人：{snapshot.AssignedDutyUserName}";
                            await _notificationService.NotifyAsync("报警", $"{snapshot.PointName} 温湿度报警，请尽快处理。{assignedTo}");
                        }
                    }
                    catch (Exception ex)
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            var offlineSnapshot = BuildOfflineSnapshot(point, weeklyAlarmCounts.GetValueOrDefault(point.Id), _modbusService.LastError ?? ex.Message);
                            UpsertSnapshot(offlineSnapshot);
                            RefreshOverview(points.Count);
                            ErrorMessage = $"读取点位“{point.Name}”失败：{offlineSnapshot.ErrorText}";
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
        if (_clearedAlarmPoints.Contains(pointId))
        {
            return false;
        }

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
    private async Task ConfirmAlarmAsync(TelemetrySnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return;
        }

        var handledBy = string.IsNullOrWhiteSpace(_session.Username) ? "未知用户" : _session.Username;
        var handledAt = DateTime.Now;
        var updated = await _databaseService.ConfirmActiveAlarmAsync(snapshot.PointId, handledBy, handledAt);
        if (!updated)
        {
            return;
        }

        var muteUntil = handledAt.AddMinutes(30);
        _alarmMuteUntilTimes[snapshot.PointId] = muteUntil;

        var current = RealtimeItems.FirstOrDefault(x => x.PointId == snapshot.PointId);
        if (current is not null)
        {
            current.AlarmRecordStatus = AlarmRecordStatus.Acknowledged;
            current.IsNotificationPaused = true;
            current.NotificationPauseText = $"已确认，通知暂停至 {muteUntil:HH:mm}";
            ReplaceSnapshot(current);
        }

        await _databaseService.AddAuditLogAsync(new AuditLog
        {
            Timestamp = handledAt,
            Username = handledBy,
            Action = "ConfirmAlarm",
            Detail = $"PointId={snapshot.PointId};HandledBy={handledBy};Until={muteUntil:yyyy-MM-dd HH:mm:ss}"
        });
    }

    [RelayCommand]
    private async Task ClearAlarmAsync(TelemetrySnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return;
        }

        var clearedBy = string.IsNullOrWhiteSpace(_session.Username) ? "未知用户" : _session.Username;
        var clearedAt = DateTime.Now;
        var updated = await _databaseService.ClearActiveAlarmAsync(snapshot.PointId, clearedBy, clearedAt);
        if (!updated)
        {
            return;
        }

        _clearedAlarmPoints.Add(snapshot.PointId);

        var current = RealtimeItems.FirstOrDefault(x => x.PointId == snapshot.PointId);
        if (current is not null)
        {
            current.IsNotificationPaused = true;
            current.NotificationPauseText = "已解除，等待状态恢复前不再通知";
            ReplaceSnapshot(current);
        }

        await _databaseService.AddAuditLogAsync(new AuditLog
        {
            Timestamp = clearedAt,
            Username = clearedBy,
            Action = "ClearAlarm",
            Detail = $"PointId={snapshot.PointId};ClearedBy={clearedBy}"
        });
    }

    private async Task RecoverIfNeededAsync(int pointId, DateTime recoveredAt)
    {
        var recovered = await _databaseService.RecoverActiveAlarmAsync(pointId, recoveredAt);
        if (recovered is null)
        {
            return;
        }

        _clearedAlarmPoints.Remove(pointId);
        _alarmMuteUntilTimes.Remove(pointId);
        _lastAlarmNotifyTimes.Remove(pointId);

        await _databaseService.AddAuditLogAsync(new AuditLog
        {
            Timestamp = recoveredAt,
            Username = string.IsNullOrWhiteSpace(_session.Username) ? "system" : _session.Username,
            Action = "RecoverAlarm",
            Detail = $"PointId={pointId};AlarmRecordId={recovered.Id}"
        });
    }

    private void ApplyAlarmUiState(TelemetrySnapshot snapshot)
    {
        if (!snapshot.IsOnline)
        {
            snapshot.IsNotificationPaused = false;
            snapshot.NotificationPauseText = string.Empty;
            return;
        }

        if (snapshot.AlarmLevel == AlarmLevel.Normal)
        {
            _alarmMuteUntilTimes.Remove(snapshot.PointId);
            _warningNotifiedPoints.Remove(snapshot.PointId);
            _clearedAlarmPoints.Remove(snapshot.PointId);
            snapshot.IsNotificationPaused = false;
            snapshot.NotificationPauseText = string.Empty;
            return;
        }

        if (snapshot.AlarmLevel == AlarmLevel.Warning)
        {
            _alarmMuteUntilTimes.Remove(snapshot.PointId);
            _clearedAlarmPoints.Remove(snapshot.PointId);
            snapshot.IsNotificationPaused = false;
            snapshot.NotificationPauseText = string.Empty;
            return;
        }

        _warningNotifiedPoints.Remove(snapshot.PointId);

        if (_clearedAlarmPoints.Contains(snapshot.PointId))
        {
            snapshot.IsNotificationPaused = true;
            snapshot.NotificationPauseText = "已解除，等待状态恢复前不再通知";
            return;
        }

        if (_alarmMuteUntilTimes.TryGetValue(snapshot.PointId, out var muteUntil))
        {
            if (snapshot.Timestamp < muteUntil)
            {
                snapshot.IsNotificationPaused = true;
                snapshot.NotificationPauseText = $"已确认，通知暂停至 {muteUntil:HH:mm}";
                return;
            }

            _alarmMuteUntilTimes.Remove(snapshot.PointId);
        }

        snapshot.IsNotificationPaused = false;
        snapshot.NotificationPauseText = string.Empty;
    }

    private TelemetrySnapshot BuildOfflineSnapshot(MonitoringPoint point, int weeklyAlarmCount, string errorText)
    {
        var existing = RealtimeItems.FirstOrDefault(x => x.PointId == point.Id);
        if (existing is null)
        {
            return new TelemetrySnapshot
            {
                PointId = point.Id,
                PointName = point.Name,
                Timestamp = DateTime.Now,
                LastSeenAt = null,
                Temperature = 0,
                Humidity = 0,
                AlarmLevel = AlarmLevel.Normal,
                AlarmRecordStatus = AlarmRecordStatus.None,
                IsOnline = false,
                WeeklyAlarmCount = weeklyAlarmCount,
                ErrorText = errorText
            };
        }

        existing.IsOnline = false;
        existing.ErrorText = errorText;
        existing.WeeklyAlarmCount = weeklyAlarmCount;
        existing.Timestamp = DateTime.Now;
        existing.NotificationPauseText = string.Empty;
        existing.IsNotificationPaused = false;
        existing.AssignedDutyUserName = string.Empty;
        existing.ResponseDeadline = null;
        existing.ResolveDeadline = null;
        existing.DutyShiftName = string.Empty;
        return existing;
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

    private void ReplaceSnapshot(TelemetrySnapshot snapshot)
    {
        var current = RealtimeItems.FirstOrDefault(x => x.PointId == snapshot.PointId);
        if (current is null)
        {
            RealtimeItems.Insert(0, snapshot);
            return;
        }

        var index = RealtimeItems.IndexOf(current);
        RealtimeItems[index] = snapshot;
        RefreshOverview();
    }

    private void RefreshOverview(int? totalPoints = null)
    {
        TotalPointCount = totalPoints ?? Math.Max(TotalPointCount, RealtimeItems.Count);
        OnlinePointCount = RealtimeItems.Count(x => x.IsOnline);
        OfflinePointCount = Math.Max(TotalPointCount - OnlinePointCount, 0);
        NormalPointCount = RealtimeItems.Count(x => x.IsOnline && x.AlarmLevel == AlarmLevel.Normal);
        WarningPointCount = RealtimeItems.Count(x => x.IsOnline && x.AlarmLevel == AlarmLevel.Warning);
        AlarmPointCount = RealtimeItems.Count(x => x.IsOnline && x.AlarmLevel == AlarmLevel.Alarm);
    }
}
