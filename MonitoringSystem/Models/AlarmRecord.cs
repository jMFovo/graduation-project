using SQLite;

namespace MonitoringSystem.Models;

[Table("alarm_records")]
public sealed class AlarmRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int PointId { get; set; }

    public string PointName { get; set; } = string.Empty;

    [Indexed]
    public DateTime StartedAt { get; set; }

    public DateTime LastAlarmAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public string ConfirmedBy { get; set; } = string.Empty;

    public DateTime? ClearedAt { get; set; }

    public string ClearedBy { get; set; } = string.Empty;

    public DateTime? RecoveredAt { get; set; }

    public AlarmRecordStatus Status { get; set; } = AlarmRecordStatus.Unhandled;

    public double MinTemperature { get; set; }

    public double MaxTemperature { get; set; }

    public double MinHumidity { get; set; }

    public double MaxHumidity { get; set; }
}
