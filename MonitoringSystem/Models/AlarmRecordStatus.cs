namespace MonitoringSystem.Models;

// 定义报警生命周期阶段。
public enum AlarmRecordStatus
{
    None = 0,
    Unhandled = 1,
    Acknowledged = 2,
    Recovered = 3
}


