using System.Security.Cryptography;

namespace MonitoringSystem.Services;

// 提供 PBKDF2 密码哈希与校验逻辑，避免账号信息以明文落库。
public static class PasswordSecurity
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    public static (string Hash, string Salt) HashPassword(string password)
    {
        // 每个密码都生成独立盐值，降低相同密码产生相同结果的风险。
        var salt = new byte[SaltSize];
        RandomNumberGenerator.Fill(salt);

        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize);

        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public static bool VerifyPassword(string password, string passwordHash, string passwordSalt)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrWhiteSpace(passwordSalt))
        {
            return false;
        }

        try
        {
            // 用同样的盐值和迭代参数重新计算，再做定长比较。
            var salt = Convert.FromBase64String(passwordSalt);
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return CryptographicOperations.FixedTimeEquals(
                hash,
                Convert.FromBase64String(passwordHash));
        }
        catch
        {
            return false;
        }
    }
}
