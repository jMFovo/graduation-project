namespace MonitoringSystem.Models;

// 实时监控卡片使用的数据模型。
// 它不是数据库表，而是把当前采样值、状态、执行器、责任人和界面显示文本组合在一起，
// 方便 DashboardPage 直接通过数据绑定显示。
public sealed class TelemetrySnapshot
{
    public int PointId { get; set; }
    public string PointName { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public DateTime? LastSeenAt { get; set; }
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public AlarmLevel AlarmLevel { get; set; }
    public AlarmRecordStatus AlarmRecordStatus { get; set; }
    public bool CoolingOn { get; set; }
    public bool HeatingOn { get; set; }
    public bool HumidifierOn { get; set; }
    public bool DehumidifierOn { get; set; }
    public bool IsOnline { get; set; } = true;
    public int WeeklyAlarmCount { get; set; }
    public bool IsNotificationPaused { get; set; }
    public string NotificationPauseText { get; set; } = string.Empty;
    public string ErrorText { get; set; } = string.Empty;
    public string AssignedDutyUserName { get; set; } = string.Empty;
    public string DutyShiftName { get; set; } = string.Empty;
    public DateTime? ResponseDeadline { get; set; }
    public DateTime? ResolveDeadline { get; set; }

    // 下面这些只读属性用于界面绑定，把业务状态转换为更适合显示的文字和颜色。
    public string DutyAssignmentText => string.IsNullOrWhiteSpace(AssignedDutyUserName)
        ? "当前未分派责任人"
        : string.IsNullOrWhiteSpace(DutyShiftName)
            ? $"责任人: {AssignedDutyUserName}"
            : $"责任人: {AssignedDutyUserName}（{DutyShiftName}）";

    public string ResponseDeadlineText => ResponseDeadline.HasValue
        ? $"响应时限: {ResponseDeadline:MM-dd HH:mm}"
        : string.Empty;

    public string ResolveDeadlineText => ResolveDeadline.HasValue
        ? $"解除时限: {ResolveDeadline:MM-dd HH:mm}"
        : string.Empty;

    public string DisplayStatus => !IsOnline
        ? "Offline"
        : AlarmLevel switch
        {
            AlarmLevel.Alarm => "Alarm",
            AlarmLevel.Warning => "Warning",
            _ => "Normal"
        };

    public Color DisplayStatusColor => !IsOnline
        ? Color.FromArgb("#6B7280")
        : AlarmLevel switch
        {
            AlarmLevel.Alarm => Color.FromArgb("#DC2626"),
            AlarmLevel.Warning => Color.FromArgb("#F59E0B"),
            _ => Color.FromArgb("#16A34A")
        };

    public Color StatusPanelColor => !IsOnline
        ? Color.FromArgb("#F3F4F6")
        : AlarmLevel switch
        {
            AlarmLevel.Alarm => Color.FromArgb("#FDECEC"),
            AlarmLevel.Warning => Color.FromArgb("#FFF7E6"),
            _ => Color.FromArgb("#ECFDF3")
        };

    public string OnlineStatusText => IsOnline ? "在线" : "离线";

    public Color OnlineStatusColor => IsOnline
        ? Color.FromArgb("#16A34A")
        : Color.FromArgb("#DC2626");

    public string AlarmLifecycleText => AlarmRecordStatus switch
    {
        AlarmRecordStatus.Unhandled => "未处理报警",
        AlarmRecordStatus.Acknowledged => "已处理报警",
        AlarmRecordStatus.Recovered => "已恢复报警",
        _ => IsOnline ? "监控中" : "连接中断"
    };

    // 只有在线、报警中、且尚未处理的报警，才显示“报警确认”按钮。
    public bool CanConfirmAlarm => IsOnline && AlarmLevel == AlarmLevel.Alarm && AlarmRecordStatus == AlarmRecordStatus.Unhandled;

    // 确认后才允许解除，保证报警生命周期按“发生 -> 确认 -> 解除 -> 恢复”推进。
    public bool CanClearAlarm => IsOnline && AlarmLevel == AlarmLevel.Alarm && AlarmRecordStatus == AlarmRecordStatus.Acknowledged;
}
