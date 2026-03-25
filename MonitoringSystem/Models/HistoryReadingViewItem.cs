namespace MonitoringSystem.Models;

public class HistoryReadingViewItem
{
    public int Id { get; set; }
    public int PointId { get; set; }
    public string PointName { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public AlarmLevel AlarmLevel { get; set; }
    public string HandledBy { get; set; } = string.Empty;
    public DateTime? HandledAt { get; set; }
    public bool HasHandler => !string.IsNullOrWhiteSpace(HandledBy);
}
