using SQLite;

namespace MonitoringSystem.Models;

// 保存每次采样的原始读数，并附带报警生命周期上下文。
[Table("sensor_readings")]
public class SensorReading
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public int PointId { get; set; }
    public string PointName { get; set; } = string.Empty;
    [Indexed]
    public DateTime Timestamp { get; set; }
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public AlarmLevel AlarmLevel { get; set; }
    public int? AlarmRecordId { get; set; }
    public AlarmRecordStatus AlarmRecordStatus { get; set; }
    [Indexed]
    public int? HandledByUserId { get; set; }
    public string HandledBy { get; set; } = string.Empty;
    public DateTime? HandledAt { get; set; }
    [Indexed]
    public int? ClearedByUserId { get; set; }
    public string ClearedBy { get; set; } = string.Empty;
    public DateTime? ClearedAt { get; set; }
    public DateTime? RecoveredAt { get; set; }
    public bool Synced { get; set; }
}


