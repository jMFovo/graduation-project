namespace MonitoringSystem.Services;

public interface INotificationService
{
    Task NotifyAsync(string title, string message);
}
