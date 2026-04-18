using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using System.Collections.ObjectModel;

namespace MonitoringSystem.ViewModels;

// 实时监控页的核心 ViewModel，负责轮询、报警、联动与总览统计。
// 这是系统最核心的业务调度层：它把设置、点位、阈值、Modbus 通信、报警通知、
// 执行器联动、SQLite 落库和值班责任分派串成一条完整的数据链。
public partial class DashboardViewModel : BaseViewModel
{
    private readonly ISettingsService _settingsService;
    private readonly IModbusService _modbusService;
    private readonly ILocalDatabaseService _databaseService;
    private readonly INotificationService _notificationService;
    private readonly IMonitoringForegroundService _monitoringForegroundService;
    private readonly UserSession _session;

    // 以下集合都以 PointId 为键，用于分别控制“报警间隔”“确认后静默”“预警只通知一次”
    // 以及“手动解除后等待恢复”的本地状态，避免重复通知打扰用户。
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
        IMonitoringForegroundService monitoringForegroundService,
        UserSession session)
    {
        _settingsService = settingsService;
        _modbusService = modbusService;
        _databaseService = databaseService;
        _notificationService = notificationService;
        _monitoringForegroundService = monitoringForegroundService;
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

        // 每次重新开始监控前清空上一轮的通知节流状态。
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
        await _monitoringForegroundService.StartAsync("温湿度监控运行中", $"{settings.ModbusIp}:{settings.ModbusPort} 后台监控已启用");

        _ = Task.Run(async () => await PollLoopAsync(settings.PollingSeconds, settings.AlarmIntervalSeconds, _cts.Token));
    }

    [RelayCommand]
    private async Task StopAsync()
    {
        _cts?.Cancel();
        _cts = null;
        _modbusService.Disconnect();
        await _monitoringForegroundService.StopAsync();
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
    }

    private async Task PollLoopAsync(int intervalSeconds, int alarmIntervalSeconds, CancellationToken cancellationToken)
    {
        try
        {
            var notifyInterval = TimeSpan.FromSeconds(Math.Max(10, alarmIntervalSeconds));

            while (!cancellationToken.IsCancellationRequested)
            {
                // 后台运行或网络抖动时连接可能被断开，因此每轮采集前先确保连接有效。
                if (!await EnsureConnectionAsync(cancellationToken))
                {
                    await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                    continue;
                }

                // 每轮先拉取点位、近 7 天报警次数和值班安排，确保卡片信息完整。
                var points = await _databaseService.GetPointsAsync();
                var weeklyAlarmCounts = await _databaseService.GetAlarmCountByPointAsync(DateTime.Now.AddDays(-7), DateTime.Now);
                var currentDuties = await _databaseService.GetCurrentDutySchedulesAsync(DateTime.Now);
                var connectionLostThisRound = false;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    CurrentDutyInfo = currentDuties.Count == 0
                        ? "当前无值班安排"
                        : $"当前值班：{string.Join("；", currentDuties.Take(3).Select(x => $"{x.PointName}-{x.Username}（{x.ShiftName}）"))}";
                });

                foreach (var point in points)
                {
                    try
                    {
                        // 逐点位读取：某个点位失败时只标记该点位离线，不影响其它点位继续采集。
                        var threshold = await _databaseService.GetThresholdAsync(point.Id);
                        var snapshot = await _modbusService.ReadSnapshotAsync(point, threshold, cancellationToken);
                        snapshot.IsOnline = true;
                        snapshot.LastSeenAt = snapshot.Timestamp;
                        snapshot.ErrorText = string.Empty;
                        snapshot.WeeklyAlarmCount = weeklyAlarmCounts.GetValueOrDefault(point.Id);
                        var currentDuty = currentDuties.FirstOrDefault(x => x.PointId == point.Id);

                        AlarmRecord? activeAlarmRecord = null;
                        if (snapshot.AlarmLevel == AlarmLevel.Alarm)
                        {
                            // 报警时创建或更新活动事件，并在首次报警时自动分派当前值班人。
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
                            // 状态恢复为非报警时，尝试结束仍处于活动中的报警事件。
                            await RecoverIfNeededAsync(point.Id, snapshot.Timestamp);
                            snapshot.AlarmRecordStatus = AlarmRecordStatus.None;
                            snapshot.AssignedDutyUserName = string.Empty;
                            snapshot.ResponseDeadline = null;
                            snapshot.ResolveDeadline = null;
                            snapshot.DutyShiftName = string.Empty;
                        }

                        ApplyAlarmUiState(snapshot);
                        await _modbusService.WriteActuatorsAsync(snapshot, cancellationToken);

                        // 无论正常、预警还是报警，采样结果都会保存到本地数据库，支撑历史查询和趋势分析。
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
                            HandledByUserId = activeAlarmRecord?.ConfirmedByUserId,
                            HandledBy = activeAlarmRecord?.ConfirmedBy ?? string.Empty,
                            HandledAt = activeAlarmRecord?.ConfirmedAt,
                            ClearedByUserId = activeAlarmRecord?.ClearedByUserId,
                            ClearedBy = activeAlarmRecord?.ClearedBy ?? string.Empty,
                            ClearedAt = activeAlarmRecord?.ClearedAt,
                            RecoveredAt = activeAlarmRecord?.RecoveredAt,
                            Synced = false
                        });

                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            // 统一在主线程更新集合，避免跨线程修改界面数据源。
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

                        if (!_modbusService.IsConnected)
                        {
                            connectionLostThisRound = true;
                            break;
                        }
                    }
                }

                if (connectionLostThisRound)
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        ConnectionStatus = "连接已中断，正在重连";
                    });

                    await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                    continue;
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
            await _monitoringForegroundService.StopAsync();
            _cts = null;
        }
    }

    private async Task<bool> EnsureConnectionAsync(CancellationToken cancellationToken)
    {
        if (_modbusService.IsConnected)
        {
            return true;
        }

        var settings = _settingsService.Load();
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ConnectionStatus = "连接已断开，尝试重连";
        });

        // 自动重连复用上一次成功保存的连接参数，不需要用户重新进入设置页。
        var reconnected = await _modbusService.ReconnectAsync(cancellationToken);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (reconnected)
            {
                ConnectionStatus = $"已连接: {settings.ModbusIp}:{settings.ModbusPort}";
                ErrorMessage = string.Empty;
            }
            else
            {
                ConnectionStatus = "连接失败";
                ErrorMessage = _modbusService.LastError ?? $"无法连接到 {settings.ModbusIp}:{settings.ModbusPort}。";
            }
        });

        return reconnected;
    }

    private bool ShouldNotifyAlarm(int pointId, DateTime now, TimeSpan notifyInterval)
    {
        // 已解除或仍处于“已确认静默期”内的报警不重复推送。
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
        // 预警只在首次进入区间时提醒一次。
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
        // 确认报警代表“值班人员已经看到并开始处理”，此时写入处理人和处理时间。
        var updated = await _databaseService.ConfirmActiveAlarmAsync(snapshot.PointId, _session.UserId > 0 ? _session.UserId : null, handledBy, handledAt);
        if (!updated)
        {
            return;
        }

        // 确认后暂时静默 30 分钟，给现场处理留出时间窗口。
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
            UserId = _session.UserId > 0 ? _session.UserId : null,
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
        // 解除报警代表人工处理动作完成，但环境是否真正恢复仍由后续采样数据自动判断。
        var updated = await _databaseService.ClearActiveAlarmAsync(snapshot.PointId, _session.UserId > 0 ? _session.UserId : null, clearedBy, clearedAt);
        if (!updated)
        {
            return;
        }

        // 手动解除后不再推送同一轮报警，直到状态真正恢复正常。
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
            UserId = _session.UserId > 0 ? _session.UserId : null,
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

        // 报警闭环结束后清理本地点位级缓存状态。
        _clearedAlarmPoints.Remove(pointId);
        _alarmMuteUntilTimes.Remove(pointId);
        _lastAlarmNotifyTimes.Remove(pointId);

        await _databaseService.AddAuditLogAsync(new AuditLog
        {
            Timestamp = recoveredAt,
            UserId = _session.UserId > 0 ? _session.UserId : null,
            Username = string.IsNullOrWhiteSpace(_session.Username) ? "system" : _session.Username,
            Action = "RecoverAlarm",
            Detail = $"PointId={pointId};AlarmRecordId={recovered.Id}"
        });
    }

    private void ApplyAlarmUiState(TelemetrySnapshot snapshot)
    {
        // 根据在线状态和报警生命周期，为卡片生成提示文字与按钮状态。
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
        // 读点失败时保留旧卡片位置，只把点位切换为离线状态。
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
        // 顶部总览完全由当前卡片集合反推，避免重复维护多份状态。
        TotalPointCount = totalPoints ?? Math.Max(TotalPointCount, RealtimeItems.Count);
        OnlinePointCount = RealtimeItems.Count(x => x.IsOnline);
        OfflinePointCount = Math.Max(TotalPointCount - OnlinePointCount, 0);
        NormalPointCount = RealtimeItems.Count(x => x.IsOnline && x.AlarmLevel == AlarmLevel.Normal);
        WarningPointCount = RealtimeItems.Count(x => x.IsOnline && x.AlarmLevel == AlarmLevel.Warning);
        AlarmPointCount = RealtimeItems.Count(x => x.IsOnline && x.AlarmLevel == AlarmLevel.Alarm);
    }
}

