namespace MonitoringSystem.Models;

// 本地保存的系统运行参数，如 Modbus 连接和轮询节奏。
public class AppSettings
{
    public string ModbusIp { get; set; } = "127.0.0.1";
    public int ModbusPort { get; set; } = 502;
    public byte Station { get; set; } = 1;
    public int PollingSeconds { get; set; } = 2;
    public int AlarmIntervalSeconds { get; set; } = 60;
    public int SelectedPointId { get; set; }
}


