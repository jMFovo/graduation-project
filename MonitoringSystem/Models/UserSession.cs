namespace MonitoringSystem.Models;

// 保存当前登录用户的最小会话信息，供全局权限判断和审计使用。
public sealed class UserSession
{
    public bool IsLoggedIn => !string.IsNullOrWhiteSpace(Username);
    public int UserId { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public UserRole Role { get; private set; } = UserRole.User;
    public bool CanDuty { get; private set; }
    public string DutyGroup { get; private set; } = string.Empty;

    public void Login(int userId, string username, UserRole role, bool canDuty, string dutyGroup)
    {
        UserId = userId;
        Username = username;
        Role = role;
        CanDuty = canDuty;
        DutyGroup = dutyGroup;
    }

    public void Logout()
    {
        UserId = 0;
        Username = string.Empty;
        Role = UserRole.User;
        CanDuty = false;
        DutyGroup = string.Empty;
    }
}


