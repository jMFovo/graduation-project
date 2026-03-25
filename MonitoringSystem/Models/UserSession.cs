namespace MonitoringSystem.Models;

public sealed class UserSession
{
    public bool IsLoggedIn => !string.IsNullOrWhiteSpace(Username);
    public string Username { get; private set; } = string.Empty;
    public UserRole Role { get; private set; } = UserRole.User;

    public void Login(string username, UserRole role)
    {
        Username = username;
        Role = role;
    }

    public void Logout()
    {
        Username = string.Empty;
        Role = UserRole.User;
    }
}
