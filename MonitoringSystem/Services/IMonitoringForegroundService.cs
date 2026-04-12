namespace MonitoringSystem.Services;

// 抽象出“监控保活”能力，Android 下使用前台服务，其它平台退化为空实现。
public interface IMonitoringForegroundService
{
    Task StartAsync(string title, string message);
    Task StopAsync();
}
