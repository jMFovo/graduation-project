using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using System.Collections.ObjectModel;

namespace MonitoringSystem.ViewModels;

public partial class AdminViewModel : BaseViewModel
{
    private readonly ILocalDatabaseService _databaseService;
    private readonly UserSession _session;
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private string status = string.Empty;

    [ObservableProperty]
    private bool isAdmin;

    [ObservableProperty]
    private bool showThresholdSection = true;

    [ObservableProperty]
    private bool showPointSection;

    [ObservableProperty]
    private bool showUserSection;

    [ObservableProperty]
    private MonitoringPoint? selectedPoint;

    [ObservableProperty]
    private MonitoringPoint? selectedManagedPoint;

    [ObservableProperty]
    private double tempWarningLow;

    [ObservableProperty]
    private double tempWarningHigh;

    [ObservableProperty]
    private double tempAlarmLow;

    [ObservableProperty]
    private double tempAlarmHigh;

    [ObservableProperty]
    private double humWarningLow;

    [ObservableProperty]
    private double humWarningHigh;

    [ObservableProperty]
    private double humAlarmLow;

    [ObservableProperty]
    private double humAlarmHigh;

    [ObservableProperty]
    private string pointFormName = string.Empty;

    [ObservableProperty]
    private int pointFormTempAddress;

    [ObservableProperty]
    private int pointFormHumAddress = 2;

    [ObservableProperty]
    private bool isEditingPoint;

    [ObservableProperty]
    private string newUsername = string.Empty;

    [ObservableProperty]
    private string newPassword = string.Empty;

    [ObservableProperty]
    private UserRole newUserRole = UserRole.User;

    public ObservableCollection<MonitoringPoint> Points { get; } = [];
    public ObservableCollection<UserAccount> Users { get; } = [];
    public ObservableCollection<UserRole> Roles { get; } = [UserRole.User, UserRole.Admin];

    public string PointActionText => IsEditingPoint ? "保存修改" : "添加点位";

    public AdminViewModel(ILocalDatabaseService databaseService, UserSession session, ISettingsService settingsService)
    {
        _databaseService = databaseService;
        _session = session;
        _settingsService = settingsService;
        Title = "管理";
    }

    partial void OnIsAdminChanged(bool value)
    {
        SaveCommand.NotifyCanExecuteChanged();
        SavePointCommand.NotifyCanExecuteChanged();
        AddUserCommand.NotifyCanExecuteChanged();
        ShowThresholdCommand.NotifyCanExecuteChanged();
        ShowPointCommand.NotifyCanExecuteChanged();
        ShowUserCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedPointChanged(MonitoringPoint? value)
    {
        SaveCommand.NotifyCanExecuteChanged();
        if (value is not null && IsAdmin)
        {
            _ = LoadThresholdForPointAsync(value.Id);
        }
    }

    partial void OnIsEditingPointChanged(bool value)
    {
        OnPropertyChanged(nameof(PointActionText));
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsAdmin = _session.Role == UserRole.Admin;
        await LoadPointsAndUsersAsync();

        var settings = _settingsService.Load();
        SelectedPoint = Points.FirstOrDefault(x => x.Id == settings.SelectedPointId) ?? Points.FirstOrDefault();

        if (!IsAdmin)
        {
            Status = "当前账号没有管理员权限。";
            return;
        }

        if (SelectedPoint is null)
        {
            Status = "当前还没有配置任何点位。";
            return;
        }

        await LoadThresholdForPointAsync(SelectedPoint.Id);
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private void ShowThreshold()
    {
        ShowThresholdSection = true;
        ShowPointSection = false;
        ShowUserSection = false;
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private void ShowPoint()
    {
        ShowThresholdSection = false;
        ShowPointSection = true;
        ShowUserSection = false;
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private void ShowUser()
    {
        ShowThresholdSection = false;
        ShowPointSection = false;
        ShowUserSection = true;
    }

    [RelayCommand(CanExecute = nameof(CanSaveThreshold))]
    private async Task SaveAsync()
    {
        if (SelectedPoint is null)
        {
            Status = "请先选择点位。";
            return;
        }

        var setting = await _databaseService.GetThresholdAsync(SelectedPoint.Id);
        setting.TempWarningLow = TempWarningLow;
        setting.TempWarningHigh = TempWarningHigh;
        setting.TempAlarmLow = TempAlarmLow;
        setting.TempAlarmHigh = TempAlarmHigh;
        setting.HumWarningLow = HumWarningLow;
        setting.HumWarningHigh = HumWarningHigh;
        setting.HumAlarmLow = HumAlarmLow;
        setting.HumAlarmHigh = HumAlarmHigh;

        await _databaseService.SaveThresholdAsync(setting);
        await _databaseService.AddAuditLogAsync(new AuditLog
        {
            Timestamp = DateTime.Now,
            Username = _session.Username,
            Action = "SaveThreshold",
            Detail = $"PointId={SelectedPoint.Id}"
        });

        Status = $"点位 {SelectedPoint.Name} 的阈值已保存。";
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private void EditPoint(MonitoringPoint? point)
    {
        if (point is null)
        {
            return;
        }

        SelectedManagedPoint = point;
        PointFormName = point.Name;
        PointFormTempAddress = point.TemperatureAddress;
        PointFormHumAddress = point.HumidityAddress;
        IsEditingPoint = true;
        Status = $"正在编辑点位：{point.Name}";
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private void CancelPointEdit()
    {
        SelectedManagedPoint = null;
        PointFormName = string.Empty;
        PointFormTempAddress = 0;
        PointFormHumAddress = 2;
        IsEditingPoint = false;
        Status = "已清空点位编辑表单。";
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private async Task SavePointAsync()
    {
        if (string.IsNullOrWhiteSpace(PointFormName))
        {
            Status = "请输入点位名称。";
            return;
        }

        if (IsEditingPoint && SelectedManagedPoint is not null)
        {
            SelectedManagedPoint.Name = PointFormName.Trim();
            SelectedManagedPoint.TemperatureAddress = (ushort)PointFormTempAddress;
            SelectedManagedPoint.HumidityAddress = (ushort)PointFormHumAddress;

            var updated = await _databaseService.UpdatePointAsync(SelectedManagedPoint);
            if (!updated)
            {
                Status = "点位名称已存在，请使用其他名称。";
                return;
            }

            await _databaseService.AddAuditLogAsync(new AuditLog
            {
                Timestamp = DateTime.Now,
                Username = _session.Username,
                Action = "UpdatePoint",
                Detail = $"PointId={SelectedManagedPoint.Id};Name={SelectedManagedPoint.Name}"
            });

            await LoadPointsAndUsersAsync();
            SelectedManagedPoint = Points.FirstOrDefault(x => x.Id == SelectedManagedPoint.Id);
            Status = "点位信息已更新。";
        }
        else
        {
            try
            {
                var point = await _databaseService.AddPointAsync(new MonitoringPoint
                {
                    Name = PointFormName.Trim(),
                    TemperatureAddress = (ushort)PointFormTempAddress,
                    HumidityAddress = (ushort)PointFormHumAddress
                });

                await _databaseService.AddAuditLogAsync(new AuditLog
                {
                    Timestamp = DateTime.Now,
                    Username = _session.Username,
                    Action = "AddPoint",
                    Detail = $"PointId={point.Id};Name={point.Name}"
                });

                await LoadPointsAndUsersAsync();
                SelectedPoint = Points.FirstOrDefault(x => x.Id == point.Id);
                Status = $"已添加点位：{point.Name}";
            }
            catch (InvalidOperationException ex)
            {
                Status = ex.Message;
                return;
            }
        }

        CancelPointEdit();
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private async Task AddUserAsync()
    {
        if (string.IsNullOrWhiteSpace(NewUsername) || string.IsNullOrWhiteSpace(NewPassword))
        {
            Status = "请输入新用户的账号和密码。";
            return;
        }

        var success = await _databaseService.AddUserAsync(new UserAccount
        {
            Username = NewUsername.Trim(),
            Password = NewPassword,
            Role = NewUserRole
        });

        if (!success)
        {
            Status = "用户名已存在，请更换。";
            return;
        }

        await _databaseService.AddAuditLogAsync(new AuditLog
        {
            Timestamp = DateTime.Now,
            Username = _session.Username,
            Action = "AddUser",
            Detail = $"Username={NewUsername.Trim()};Role={NewUserRole}"
        });

        await LoadPointsAndUsersAsync();
        Status = $"已添加用户：{NewUsername.Trim()}";
        NewUsername = string.Empty;
        NewPassword = string.Empty;
        NewUserRole = UserRole.User;
    }

    private async Task LoadPointsAndUsersAsync()
    {
        var points = await _databaseService.GetPointsAsync();
        Points.Clear();
        foreach (var point in points)
        {
            Points.Add(point);
        }

        Users.Clear();
        if (IsAdmin)
        {
            var users = await _databaseService.GetUsersAsync();
            foreach (var user in users)
            {
                Users.Add(user);
            }
        }
    }

    private async Task LoadThresholdForPointAsync(int pointId)
    {
        var setting = await _databaseService.GetThresholdAsync(pointId);
        TempWarningLow = setting.TempWarningLow;
        TempWarningHigh = setting.TempWarningHigh;
        TempAlarmLow = setting.TempAlarmLow;
        TempAlarmHigh = setting.TempAlarmHigh;
        HumWarningLow = setting.HumWarningLow;
        HumWarningHigh = setting.HumWarningHigh;
        HumAlarmLow = setting.HumAlarmLow;
        HumAlarmHigh = setting.HumAlarmHigh;

        var point = await _databaseService.GetPointAsync(pointId);
        if (point is not null)
        {
            Status = $"当前正在配置点位：{point.Name}";
        }
    }

    private bool CanManage()
    {
        return IsAdmin;
    }

    private bool CanSaveThreshold()
    {
        return IsAdmin && SelectedPoint is not null;
    }
}
