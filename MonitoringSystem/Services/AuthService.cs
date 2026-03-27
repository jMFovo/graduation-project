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
        if (account is null)
        {
            return null;
        }

        if (PasswordSecurity.VerifyPassword(password, account.PasswordHash, account.PasswordSalt))
        {
            return account;
        }

        if (account.Password == password)
        {
            var (hash, salt) = PasswordSecurity.HashPassword(password);
            await _databaseService.UpdateUserPasswordAsync(account.Id, hash, salt);
            account.PasswordHash = hash;
            account.PasswordSalt = salt;
            account.Password = string.Empty;
            return account;
        }

        return null;
    }
}
