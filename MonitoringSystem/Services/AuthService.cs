using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

public class AuthService : IAuthService
{
    private readonly ILocalDatabaseService _databaseService;

    public AuthService(ILocalDatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task<UserAccount?> LoginAsync(string username, string password)
    {
        await _databaseService.EnsureSeedDataAsync();

        var account = await _databaseService.GetUserAsync(username);
        if (account is null || account.Password != password)
        {
            return null;
        }

        return account;
    }
}
