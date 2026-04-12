namespace MonitoringSystem.Models;

// 自绘趋势图使用的数据点，额外标记温湿度对应的预警/报警等级。
public sealed class SimpleHistoryChartPoint
{
    public DateTime Timestamp { get; set; }
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public AlarmLevel TemperatureLevel { get; set; }
    public AlarmLevel HumidityLevel { get; set; }
}


