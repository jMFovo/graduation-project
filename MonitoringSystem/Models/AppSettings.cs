namespace MonitoringSystem.Models;

public class AppSettings
{
    public string ModbusIp { get; set; } = "127.0.0.1";
    public int ModbusPort { get; set; } = 502;
    public byte Station { get; set; } = 1;
    public int PollingSeconds { get; set; } = 2;
    public int AlarmIntervalSeconds { get; set; } = 60;
    public int SelectedPointId { get; set; }
}
