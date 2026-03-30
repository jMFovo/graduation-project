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
    private bool showDutySection;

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

    [ObservableProperty]
    private UserAccount? selectedDutyManagedUser;

    [ObservableProperty]
    private bool dutyCanDuty;

    [ObservableProperty]
    private string dutyPhone = string.Empty;

    [ObservableProperty]
    private string dutyGroup = string.Empty;

    [ObservableProperty]
    private UserAccount? selectedScheduleUser;

    [ObservableProperty]
    private string dutyShiftName = "白班";

    [ObservableProperty]
    private DateTime dutyStartDate = DateTime.Today;

    [ObservableProperty]
    private TimeSpan dutyStartClock = new(8, 0, 0);

    [ObservableProperty]
    private DateTime dutyEndDate = DateTime.Today;

    [ObservableProperty]
    private TimeSpan dutyEndClock = new(17, 0, 0);

    [ObservableProperty]
    private string dutyRemark = string.Empty;

    [ObservableProperty]
    private string dutyCurrentSummary = "当前无值班安排";

    [ObservableProperty]
    private int pendingAlarmCount;

    [ObservableProperty]
    private UserAccount? selectedHandoverToUser;

    [ObservableProperty]
    private string handoverRemark = string.Empty;

    public ObservableCollection<MonitoringPoint> Points { get; } = [];
    public ObservableCollection<UserAccount> Users { get; } = [];
    public ObservableCollection<UserAccount> DutyUsers { get; } = [];
    public ObservableCollection<DutySchedule> DutySchedules { get; } = [];
    public ObservableCollection<HandoverRecord> HandoverRecords { get; } = [];
    public ObservableCollection<string> DutyStatisticsLines { get; } = [];
    public ObservableCollection<UserRole> Roles { get; } = [UserRole.User, UserRole.Admin];

    public string PointActionText => IsEditingPoint ? "保存修改" : "添加点位";
    public string DutyUserActionText => SelectedDutyManagedUser is null ? "保存值班信息" : $"保存 {SelectedDutyManagedUser.Username} 的值班信息";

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
        SaveDutyUserCommand.NotifyCanExecuteChanged();
        SaveDutyScheduleCommand.NotifyCanExecuteChanged();
        CreateHandoverCommand.NotifyCanExecuteChanged();
        ShowThresholdCommand.NotifyCanExecuteChanged();
        ShowPointCommand.NotifyCanExecuteChanged();
        ShowUserCommand.NotifyCanExecuteChanged();
        ShowDutyCommand.NotifyCanExecuteChanged();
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

    partial void OnSelectedDutyManagedUserChanged(UserAccount? value)
    {
        if (value is null)
        {
            DutyCanDuty = false;
            DutyPhone = string.Empty;
            DutyGroup = string.Empty;
        }
        else
        {
            DutyCanDuty = value.CanDuty;
            DutyPhone = value.Phone;
            DutyGroup = value.DutyGroup;
        }

        OnPropertyChanged(nameof(DutyUserActionText));
        SaveDutyUserCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedHandoverToUserChanged(UserAccount? value)
    {
        CreateHandoverCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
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

            if (ShowDutySection)
            {
                await LoadDutyDataAsync();
            }
        }
        catch (Exception ex)
        {
            Status = $"管理页初始化失败：{ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private void ShowThreshold()
    {
        ShowThresholdSection = true;
        ShowPointSection = false;
        ShowUserSection = false;
        ShowDutySection = false;
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private void ShowPoint()
    {
        ShowThresholdSection = false;
        ShowPointSection = true;
        ShowUserSection = false;
        ShowDutySection = false;
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private void ShowUser()
    {
        ShowThresholdSection = false;
        ShowPointSection = false;
        ShowUserSection = true;
        ShowDutySection = false;
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private async Task ShowDutyAsync()
    {
        ShowThresholdSection = false;
        ShowPointSection = false;
        ShowUserSection = false;
        ShowDutySection = true;

        try
        {
            await LoadDutyDataAsync();
        }
        catch (Exception ex)
        {
            Status = $"值班数据加载失败：{ex.Message}";
        }
    }

    [RelayCommand]
    public async Task RefreshDutyPanelAsync()
    {
        if (!IsAdmin || !ShowDutySection)
        {
            return;
        }

        try
        {
            await LoadDutyDataAsync();
        }
        catch (Exception ex)
        {
            Status = $"刷新值班数据失败：{ex.Message}";
        }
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

        try
        {
            var username = NewUsername.Trim();
            var role = NewUserRole;

            var success = await _databaseService.AddUserAsync(new UserAccount
            {
                Username = username,
                Password = NewPassword,
                Role = role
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
                Detail = $"Username={username};Role={role}"
            });

            await LoadPointsAndUsersAsync();
            if (ShowDutySection)
            {
                await LoadDutyDataAsync();
            }

            Status = $"已添加用户：{username}";
            NewUsername = string.Empty;
            NewPassword = string.Empty;
            NewUserRole = UserRole.User;
        }
        catch (Exception ex)
        {
            Status = $"添加用户失败：{ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanSaveDutyUser))]
    private async Task SaveDutyUserAsync()
    {
        if (SelectedDutyManagedUser is null)
        {
            Status = "请先选择需要维护的用户。";
            return;
        }

        try
        {
            var selectedUserId = SelectedDutyManagedUser.Id;
            var selectedUsername = SelectedDutyManagedUser.Username;

            var updated = await _databaseService.UpdateUserDutyInfoAsync(
                selectedUserId,
                DutyCanDuty,
                DutyPhone,
                DutyGroup);

            if (!updated)
            {
                Status = "值班信息保存失败。";
                return;
            }

            await _databaseService.AddAuditLogAsync(new AuditLog
            {
                Timestamp = DateTime.Now,
                Username = _session.Username,
                Action = "SaveDutyUser",
                Detail = $"UserId={selectedUserId};CanDuty={DutyCanDuty};DutyGroup={DutyGroup.Trim()}"
            });

            await LoadPointsAndUsersAsync();
            await LoadDutyDataAsync();
            SelectedDutyManagedUser = Users.FirstOrDefault(x => x.Id == selectedUserId);
            Status = $"已保存 {selectedUsername} 的值班信息。";
        }
        catch (Exception ex)
        {
            Status = $"保存值班信息失败：{ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private async Task SaveDutyScheduleAsync()
    {
        if (SelectedScheduleUser is null)
        {
            Status = "请先选择值班人员。";
            return;
        }

        try
        {
            var selectedUserId = SelectedScheduleUser.Id;
            var selectedUsername = SelectedScheduleUser.Username;
            var selectedUserCanDuty = SelectedScheduleUser.CanDuty;

            if (!selectedUserCanDuty)
            {
                Status = "当前用户未启用值班资格，请先在值班人员管理中启用。";
                return;
            }

            var start = DutyStartDate.Date + DutyStartClock;
            var end = DutyEndDate.Date + DutyEndClock;
            if (end <= start)
            {
                Status = "值班结束时间必须晚于开始时间。";
                return;
            }

            var shiftName = string.IsNullOrWhiteSpace(DutyShiftName) ? "默认班次" : DutyShiftName.Trim();
            var remark = DutyRemark.Trim();

            var schedule = new DutySchedule
            {
                UserId = selectedUserId,
                Username = selectedUsername,
                ShiftName = shiftName,
                StartTime = start,
                EndTime = end,
                IsEnabled = true,
                Remark = remark
            };

            await _databaseService.SaveDutyScheduleAsync(schedule);
            await _databaseService.AddAuditLogAsync(new AuditLog
            {
                Timestamp = DateTime.Now,
                Username = _session.Username,
                Action = "SaveDutySchedule",
                Detail = $"UserId={schedule.UserId};Shift={schedule.ShiftName};Start={schedule.StartTime:yyyy-MM-dd HH:mm};End={schedule.EndTime:yyyy-MM-dd HH:mm}"
            });

            await LoadDutyDataAsync();
            SelectedScheduleUser = DutyUsers.FirstOrDefault(x => x.Id == selectedUserId);
            DutyShiftName = "白班";
            DutyStartDate = DateTime.Today;
            DutyEndDate = DateTime.Today;
            DutyStartClock = new TimeSpan(8, 0, 0);
            DutyEndClock = new TimeSpan(17, 0, 0);
            DutyRemark = string.Empty;
            Status = $"值班排班已保存：{selectedUsername} - {shiftName}";
        }
        catch (Exception ex)
        {
            Status = $"保存值班排班失败：{ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanManage))]
    private async Task DeleteDutyScheduleAsync(DutySchedule? schedule)
    {
        if (schedule is null)
        {
            return;
        }

        try
        {
            var scheduleId = schedule.Id;
            var scheduleUser = schedule.Username;
            var scheduleShift = schedule.ShiftName;

            var deleted = await _databaseService.DeleteDutyScheduleAsync(scheduleId);
            if (!deleted)
            {
                Status = "删除值班排班失败。";
                return;
            }

            await _databaseService.AddAuditLogAsync(new AuditLog
            {
                Timestamp = DateTime.Now,
                Username = _session.Username,
                Action = "DeleteDutySchedule",
                Detail = $"ScheduleId={scheduleId};User={scheduleUser};Shift={scheduleShift}"
            });

            await LoadDutyDataAsync();
            Status = $"值班排班已删除：{scheduleUser} - {scheduleShift}";
        }
        catch (Exception ex)
        {
            Status = $"删除值班排班失败：{ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanCreateHandover))]
    private async Task CreateHandoverAsync()
    {
        if (SelectedHandoverToUser is null)
        {
            Status = "请先选择接班人。";
            return;
        }

        try
        {
            var currentDuty = await _databaseService.GetCurrentDutyScheduleAsync(DateTime.Now);
            if (currentDuty is null)
            {
                Status = "当前没有正在生效的值班安排，无法交接班。";
                return;
            }

            if (currentDuty.UserId == SelectedHandoverToUser.Id)
            {
                Status = "接班人不能与当前值班人相同。";
                return;
            }

            if (!SelectedHandoverToUser.CanDuty)
            {
                Status = "接班人未启用值班资格。";
                return;
            }

            var handoverTime = DateTime.Now;
            var transferredCount = await _databaseService.TransferActiveAlarmsAsync(
                currentDuty.UserId,
                currentDuty.Username,
                SelectedHandoverToUser.Id,
                SelectedHandoverToUser.Username,
                handoverTime,
                handoverTime.AddMinutes(10),
                handoverTime.AddMinutes(30));

            await _databaseService.SaveHandoverRecordAsync(new HandoverRecord
            {
                FromUserId = currentDuty.UserId,
                FromUsername = currentDuty.Username,
                ToUserId = SelectedHandoverToUser.Id,
                ToUsername = SelectedHandoverToUser.Username,
                HandoverTime = handoverTime,
                PendingAlarmCount = transferredCount,
                Remark = HandoverRemark.Trim()
            });

            await _databaseService.AddAuditLogAsync(new AuditLog
            {
                Timestamp = handoverTime,
                Username = _session.Username,
                Action = "CreateHandover",
                Detail = $"From={currentDuty.Username};To={SelectedHandoverToUser.Username};Pending={transferredCount}"
            });

            await LoadDutyDataAsync();
            HandoverRemark = string.Empty;
            SelectedHandoverToUser = null;
            Status = $"交接班已完成，已移交未处理报警 {transferredCount} 条。";
        }
        catch (Exception ex)
        {
            Status = $"交接班失败：{ex.Message}";
        }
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

    private async Task LoadDutyDataAsync()
    {
        var selectedDutyUserId = SelectedDutyManagedUser?.Id;
        var selectedScheduleUserId = SelectedScheduleUser?.Id;
        var selectedHandoverToUserId = SelectedHandoverToUser?.Id;

        DutyUsers.Clear();
        var dutyUsers = await _databaseService.GetDutyUsersAsync();
        foreach (var user in dutyUsers)
        {
            DutyUsers.Add(user);
        }

        DutySchedules.Clear();
        var schedules = await _databaseService.GetDutySchedulesAsync();
        foreach (var schedule in schedules.Take(20))
        {
            DutySchedules.Add(schedule);
        }

        SelectedDutyManagedUser = Users.FirstOrDefault(x => x.Id == selectedDutyUserId);
        SelectedScheduleUser = DutyUsers.FirstOrDefault(x => x.Id == selectedScheduleUserId);
        SelectedHandoverToUser = DutyUsers.FirstOrDefault(x => x.Id == selectedHandoverToUserId);

        var currentDuty = await _databaseService.GetCurrentDutyScheduleAsync(DateTime.Now);
        DutyCurrentSummary = currentDuty is null
            ? "当前无值班安排"
            : $"当前值班：{currentDuty.Username}（{currentDuty.ShiftName}） {currentDuty.StartTime:MM-dd HH:mm} - {currentDuty.EndTime:MM-dd HH:mm}";

        var activeAlarms = await _databaseService.GetActiveAlarmsAsync();
        PendingAlarmCount = activeAlarms.Count;

        DutyStatisticsLines.Clear();
        var alarmRecords = await _databaseService.QueryAlarmRecordsAsync(DateTime.Now.AddDays(-7), DateTime.Now);
        foreach (var group in alarmRecords
                     .Where(x => !string.IsNullOrWhiteSpace(x.AssignedUsername))
                     .GroupBy(x => x.AssignedUsername)
                     .OrderByDescending(x => x.Count()))
        {
            var respondedInTime = group.Count(x => x.RespondedInTime);
            var resolvedInTime = group.Count(x => x.ResolvedInTime);
            DutyStatisticsLines.Add($"{group.Key} | 分派 {group.Count()} 次 | 响应及时 {respondedInTime} 次 | 解除及时 {resolvedInTime} 次");
        }

        if (DutyStatisticsLines.Count == 0)
        {
            DutyStatisticsLines.Add("近7天暂无责任分派统计数据。");
        }

        HandoverRecords.Clear();
        var handovers = await _databaseService.GetHandoverRecordsAsync();
        foreach (var handover in handovers)
        {
            HandoverRecords.Add(handover);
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

    private bool CanManage() => IsAdmin;

    private bool CanSaveThreshold() => IsAdmin && SelectedPoint is not null;

    private bool CanSaveDutyUser() => IsAdmin && SelectedDutyManagedUser is not null;

    private bool CanCreateHandover() => IsAdmin && SelectedHandoverToUser is not null;
}
