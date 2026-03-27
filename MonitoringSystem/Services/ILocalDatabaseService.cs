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
    Task<UserAccount?> GetUserAsync(string username);
    Task UpdateUserPasswordAsync(int userId, string passwordHash, string passwordSalt);
    Task<bool> AddUserAsync(UserAccount user);
    Task AddReadingAsync(SensorReading reading);
    Task<AlarmRecord?> GetActiveAlarmAsync(int pointId);
    Task<AlarmRecord> UpsertActiveAlarmAsync(int pointId, string pointName, DateTime timestamp, double temperature, double humidity);
    Task<bool> ConfirmActiveAlarmAsync(int pointId, string handledBy, DateTime handledAt);
    Task<bool> ClearActiveAlarmAsync(int pointId, string clearedBy, DateTime clearedAt);
    Task<AlarmRecord?> RecoverActiveAlarmAsync(int pointId, DateTime recoveredAt);
    Task<List<AlarmRecord>> QueryAlarmRecordsAsync(DateTime start, DateTime end, int? pointId = null);
    Task<Dictionary<int, int>> GetAlarmCountByPointAsync(DateTime start, DateTime end);
    Task<List<SensorReading>> QueryReadingsAsync(DateTime start, DateTime end, int? pointId = null);
    Task<int> MarkAsSyncedAsync(IEnumerable<int> ids);
    Task AddAuditLogAsync(AuditLog log);
    Task<List<AuditLog>> GetAuditLogsAsync(int take = 200);
}
