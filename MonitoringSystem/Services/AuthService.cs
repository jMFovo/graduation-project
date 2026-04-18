using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

// 负责登录认证，只基于哈希密码进行校验。
// 页面层不直接访问数据库，统一通过该服务完成“查找账号 -> 校验密码 -> 返回用户”的认证流程。
public class AuthService : IAuthService
{
    private readonly ILocalDatabaseService _databaseService;

    public AuthService(ILocalDatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task<UserAccount?> LoginAsync(string username, string password)
    {
        // 首次启动时确保默认管理员、默认用户和默认点位已创建，便于演示和测试。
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
