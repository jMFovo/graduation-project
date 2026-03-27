namespace MonitoringSystem.Models;

public sealed class PointComparisonItem
{
    public int PointId { get; set; }
    public string PointName { get; set; } = string.Empty;
    public int ReadingCount { get; set; }
    public int AlarmCount { get; set; }
    public double TempMin { get; set; }
    public double TempMax { get; set; }
    public double TempAverage { get; set; }
    public double HumMin { get; set; }
    public double HumMax { get; set; }
    public double HumAverage { get; set; }
}
