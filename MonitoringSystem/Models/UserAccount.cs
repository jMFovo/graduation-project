using SQLite;

namespace MonitoringSystem.Models;

[Table("user_accounts")]
public sealed class UserAccount
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique]
    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string PasswordSalt { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public bool CanDuty { get; set; }

    public string Phone { get; set; } = string.Empty;

    public string DutyGroup { get; set; } = string.Empty;
}
