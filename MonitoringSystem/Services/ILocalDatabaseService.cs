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
    Task<bool> AddUserAsync(UserAccount user);
    Task AddReadingAsync(SensorReading reading);
    Task<bool> MarkLatestAlarmHandledAsync(int pointId, string handledBy, DateTime handledAt);
    Task<List<SensorReading>> QueryReadingsAsync(DateTime start, DateTime end, int? pointId = null);
    Task<int> MarkAsSyncedAsync(IEnumerable<int> ids);
    Task AddAuditLogAsync(AuditLog log);
    Task<List<AuditLog>> GetAuditLogsAsync(int take = 200);
}
