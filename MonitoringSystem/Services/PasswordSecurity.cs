using System.Security.Cryptography;

namespace MonitoringSystem.Services;

// 提供 PBKDF2 密码哈希与校验逻辑，避免账号密码以明文形式保存到 SQLite。
// 答辩说明：
// 1. Salt 表示“盐值”，每个用户独立生成，用来避免相同密码得到相同哈希结果。
// 2. Hash 表示密码经过不可逆计算后的结果，登录时只重新计算并比较哈希，不还原原密码。
// 3. Iterations 表示重复计算次数，次数越高，暴力破解成本越高。
public static class PasswordSecurity
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    public static (string Hash, string Salt) HashPassword(string password)
    {
        // 每个密码都生成独立盐值，降低相同密码产生相同哈希结果的风险。
        // 例如两个用户都设置 123456，最终数据库中保存的 PasswordHash 也不相同。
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
            // 登录校验时，使用数据库中保存的盐值重新计算一次哈希。
            // FixedTimeEquals 用定长比较方式减少通过比较耗时推测密码的风险。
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
