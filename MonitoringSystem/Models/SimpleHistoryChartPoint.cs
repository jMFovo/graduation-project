namespace MonitoringSystem.Models;

public sealed class SimpleHistoryChartPoint
{
    public DateTime Timestamp { get; set; }
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public AlarmLevel TemperatureLevel { get; set; }
    public AlarmLevel HumidityLevel { get; set; }
}
