using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

public interface ILocalDatabaseService
{
    Task InitializeAsync();
    Task EnsureSeedDataAsync();
    Task<List<MonitoringPoint>> GetPointsAsync();
    Task<MonitoringPoint?> GetPointAsync(int pointId);
    Task<bool> PointNameExistsAsync(string name, int? excludePointId = null);
    Task<MonitoringPoint> AddPointAsync(MonitoringPoint point);
    Task<bool> UpdatePointAsync(MonitoringPoint point);
    Task<ThresholdSetting> GetThresholdAsync(int pointId);
    Task SaveThresholdAsync(ThresholdSetting setting);
    Task<List<UserAccount>> GetUsersAsync();
    Task<List<UserAccount>> GetDutyUsersAsync();
    Task<UserAccount?> GetUserAsync(string username);
    Task<bool> AddUserAsync(string username, string password, UserRole role);
    Task<bool> UpdateUserDutyInfoAsync(int userId, bool canDuty, string phone, string dutyGroup);
    Task<List<DutySchedule>> GetDutySchedulesAsync(DateTime? date = null);
    Task<List<DutySchedule>> GetCurrentDutySchedulesAsync(DateTime at);
    Task<DutySchedule?> GetCurrentDutyScheduleAsync(DateTime at, int? pointId = null);
    Task SaveDutyScheduleAsync(DutySchedule schedule);
    Task<bool> DeleteDutyScheduleAsync(int scheduleId);
    Task<List<HandoverRecord>> GetHandoverRecordsAsync(int take = 50);
    Task SaveHandoverRecordAsync(HandoverRecord record);
    Task AddReadingAsync(SensorReading reading);
    Task<AlarmRecord?> GetActiveAlarmAsync(int pointId);
    Task<List<AlarmRecord>> GetActiveAlarmsAsync();
    Task<AlarmRecord> UpsertActiveAlarmAsync(int pointId, string pointName, DateTime timestamp, double temperature, double humidity);
    Task<bool> AssignActiveAlarmAsync(int pointId, int? assignedUserId, string assignedUsername, DateTime assignedAt, DateTime? responseDeadline, DateTime? resolveDeadline);
    Task<int> TransferActiveAlarmsAsync(int pointId, int fromUserId, string fromUsername, int toUserId, string toUsername, DateTime assignedAt, DateTime? responseDeadline, DateTime? resolveDeadline);
    Task<bool> ConfirmActiveAlarmAsync(int pointId, int? handledByUserId, string handledBy, DateTime handledAt);
    Task<bool> ClearActiveAlarmAsync(int pointId, int? clearedByUserId, string clearedBy, DateTime clearedAt);
    Task<AlarmRecord?> RecoverActiveAlarmAsync(int pointId, DateTime recoveredAt);
    Task<List<AlarmRecord>> QueryAlarmRecordsAsync(DateTime start, DateTime end, int? pointId = null);
    Task<Dictionary<int, int>> GetAlarmCountByPointAsync(DateTime start, DateTime end);
    Task<List<SensorReading>> QueryReadingsAsync(DateTime start, DateTime end, int? pointId = null);
    Task<int> MarkAsSyncedAsync(IEnumerable<int> ids);
    Task AddAuditLogAsync(AuditLog log);
    Task<List<AuditLog>> GetAuditLogsAsync(int take = 200);
}
