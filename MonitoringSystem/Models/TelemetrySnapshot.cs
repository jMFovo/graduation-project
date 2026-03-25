namespace MonitoringSystem.Models;

public sealed class TelemetrySnapshot
{
    public int PointId { get; set; }
    public string PointName { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public AlarmLevel AlarmLevel { get; set; }
    public bool CoolingOn { get; set; }
    public bool HeatingOn { get; set; }
    public bool HumidifierOn { get; set; }
    public bool DehumidifierOn { get; set; }
    public bool CanHandleAlarm { get; set; }
    public bool IsNotificationPaused { get; set; }
    public string NotificationPauseText { get; set; } = string.Empty;
}
