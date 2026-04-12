using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitoringSystem.Models;
using MonitoringSystem.Services;

namespace MonitoringSystem.ViewModels;

// 处理登录页输入校验、记住账号与登录后会话初始化。
public partial class LoginViewModel : BaseViewModel
{
    private const string RememberUsernameKey = "remember_username";
    private const string SavedUsernameKey = "saved_username";

    private readonly IAuthService _authService;
    private readonly UserSession _session;
    private readonly ILocalDatabaseService _db;

    [ObservableProperty]
    private string username = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private bool rememberUsername;

    [ObservableProperty]
    private string statusMessage = "请输入账号和密码";

    [ObservableProperty]
    private Color statusMessageColor = Colors.Gray;

    public Func<Task>? LoginSucceeded { get; set; }

    public LoginViewModel(IAuthService authService, UserSession session, ILocalDatabaseService db)
    {
        _authService = authService;
        _session = session;
        _db = db;
        Title = "登录";

        // 若用户勾选过“记住账号”，则启动时直接回填用户名。
        RememberUsername = Preferences.Get(RememberUsernameKey, false);
        if (RememberUsername)
        {
            Username = Preferences.Get(SavedUsernameKey, string.Empty);
        }
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            StatusMessage = "请输入完整的账号和密码";
            StatusMessageColor = Colors.Red;
            return;
        }

        IsBusy = true;
        var user = await _authService.LoginAsync(Username.Trim(), Password.Trim());
        if (user is null)
        {
            StatusMessage = "账号或密码错误";
            StatusMessageColor = Colors.Red;
            Password = string.Empty;
            IsBusy = false;
            return;
        }

        // 登录成功后同步会话信息，供全局权限判断使用。
        _session.Login(user.Id, user.Username, user.Role, user.CanDuty, user.DutyGroup);
        SaveRememberedUsername();

        await _db.AddAuditLogAsync(new AuditLog
        {
            Timestamp = DateTime.Now,
            UserId = user.Id,
            Username = user.Username,
            Action = "Login",
            Detail = $"Role={user.Role}"
        });

        StatusMessage = "登录成功";
        StatusMessageColor = Colors.Gray;
        Password = string.Empty;
        IsBusy = false;

        if (LoginSucceeded is not null)
        {
            await LoginSucceeded.Invoke();
        }
    }

    private void SaveRememberedUsername()
    {
        // 仅保存账号名，不在本地缓存密码。
        Preferences.Set(RememberUsernameKey, RememberUsername);
        if (RememberUsername)
        {
            Preferences.Set(SavedUsernameKey, Username.Trim());
            return;
        }

        Preferences.Remove(SavedUsernameKey);
    }
}
