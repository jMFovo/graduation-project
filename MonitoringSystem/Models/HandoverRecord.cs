using SQLite;

namespace MonitoringSystem.Models;

[Table("handover_records")]
public sealed class HandoverRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int FromUserId { get; set; }

    public string FromUsername { get; set; } = string.Empty;

    public int ToUserId { get; set; }

    public string ToUsername { get; set; } = string.Empty;

    [Indexed]
    public DateTime HandoverTime { get; set; }

    public int PendingAlarmCount { get; set; }

    public string Remark { get; set; } = string.Empty;

    public string DisplayText => $"{FromUsername} -> {ToUsername} | {HandoverTime:MM-dd HH:mm} | 未处理报警 {PendingAlarmCount} 条";
}
