using SQLite;

namespace MonitoringSystem.Models;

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
    public string HandledBy { get; set; } = string.Empty;
    public DateTime? HandledAt { get; set; }
    public string ClearedBy { get; set; } = string.Empty;
    public DateTime? ClearedAt { get; set; }
    public DateTime? RecoveredAt { get; set; }
    public bool Synced { get; set; }
}
