namespace MonitoringSystem.Services;

// 非 Android 平台不需要额外保活逻辑，保留空实现方便共享业务代码调用。
public sealed class MonitoringForegroundService : IMonitoringForegroundService
{
    public Task StartAsync(string title, string message) => Task.CompletedTask;

    public Task StopAsync() => Task.CompletedTask;
}
