namespace MonitoringSystem.Services;

// 抽象出“监控保活”能力，Android 下使用前台服务，其它平台退化为空实现。
public interface IMonitoringForegroundService
{
    // 开始监控时调用：Android 会显示前台服务通知，其它平台保持空实现。
    Task StartAsync(string title, string message);

    // 停止监控时调用：关闭前台服务通知，释放后台保活状态。
    Task StopAsync();
}
