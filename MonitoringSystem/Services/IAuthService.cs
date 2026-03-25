using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

public interface IAuthService
{
    Task<UserAccount?> LoginAsync(string username, string password);
}
