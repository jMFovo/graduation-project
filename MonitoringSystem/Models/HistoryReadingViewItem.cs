namespace MonitoringSystem.Models;

// 历史页展示对象，在采样记录基础上补充状态文本与展示字段。
public class HistoryReadingViewItem
{
    public int Id { get; set; }
    public int PointId { get; set; }
    public string PointName { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public AlarmLevel AlarmLevel { get; set; }
    public int? AlarmRecordId { get; set; }
    public AlarmRecordStatus AlarmRecordStatus { get; set; }
    public string HandledBy { get; set; } = string.Empty;
    public DateTime? HandledAt { get; set; }
    public string ClearedBy { get; set; } = string.Empty;
    public DateTime? ClearedAt { get; set; }
    public DateTime? RecoveredAt { get; set; }
    public bool HasHandler => !string.IsNullOrWhiteSpace(HandledBy);
    public bool HasAlarmRecord => AlarmRecordId.HasValue;

    public string AlarmRecordStatusText => AlarmRecordStatus switch
    {
        AlarmRecordStatus.Unhandled => "未处理报警",
        AlarmRecordStatus.Acknowledged => "已处理报警",
        AlarmRecordStatus.Recovered => "已恢复报警",
        _ => AlarmLevel switch
        {
            AlarmLevel.Alarm => "报警",
            AlarmLevel.Warning => "预警",
            _ => "正常"
        }
    };
}


