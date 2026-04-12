using SQLite;

namespace MonitoringSystem.Models;

// 保存单个点位的温湿度预警、报警阈值和回差参数。
[Table("threshold_settings")]
public class ThresholdSetting
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Unique]
    public int PointId { get; set; }
    public double TempWarningLow { get; set; } = 5;
    public double TempWarningHigh { get; set; } = 28;
    public double TempAlarmLow { get; set; } = 2;
    public double TempAlarmHigh { get; set; } = 32;
    public double HumWarningLow { get; set; } = 35;
    public double HumWarningHigh { get; set; } = 75;
    public double HumAlarmLow { get; set; } = 25;
    public double HumAlarmHigh { get; set; } = 85;
    public double Hysteresis { get; set; } = 1;
}


