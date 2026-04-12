using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

// 负责登录认证，只基于哈希密码进行校验。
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
        if (account is null)
        {
            return null;
        }

        return PasswordSecurity.VerifyPassword(password, account.PasswordHash, account.PasswordSalt)
            ? account
            : null;
    }
}
