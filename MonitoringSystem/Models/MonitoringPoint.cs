using SQLite;

namespace MonitoringSystem.Models;

// 描述仓库中的一个监测点位及其对应的 Modbus 地址。
[Table("monitoring_points")]
public class MonitoringPoint
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique]
    public string Name { get; set; } = string.Empty;

    public ushort TemperatureAddress { get; set; } = 0;

    public ushort HumidityAddress { get; set; } = 2;
}


