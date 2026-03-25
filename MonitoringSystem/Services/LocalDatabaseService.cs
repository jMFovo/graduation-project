using MonitoringSystem.Models;
using SQLite;

namespace MonitoringSystem.Services;

public class LocalDatabaseService : ILocalDatabaseService
{
    private readonly SQLiteAsyncConnection _db;
    private bool _initialized;

    public LocalDatabaseService()
    {
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "monitoring.db3");
        _db = new SQLiteAsyncConnection(dbPath);
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _db.CreateTableAsync<MonitoringPoint>();
        await _db.CreateTableAsync<ThresholdSetting>();
        await _db.CreateTableAsync<SensorReading>();
        await _db.CreateTableAsync<AuditLog>();
        await _db.CreateTableAsync<UserAccount>();
        _initialized = true;
    }

    public async Task EnsureSeedDataAsync()
    {
        await InitializeAsync();

        var pointCount = await _db.Table<MonitoringPoint>().CountAsync();
        if (pointCount == 0)
        {
            var point = new MonitoringPoint
            {
                Name = "仓库1号点位",
                TemperatureAddress = 0,
                HumidityAddress = 2
            };

            await _db.InsertAsync(point);
            var insertedPoint = await _db.Table<MonitoringPoint>().OrderByDescending(x => x.Id).FirstAsync();
            await EnsureThresholdForPointAsync(insertedPoint.Id);
        }

        var userCount = await _db.Table<UserAccount>().CountAsync();
        if (userCount == 0)
        {
            await _db.InsertAllAsync(new[]
            {
                new UserAccount { Username = "admin", Password = "123456", Role = UserRole.Admin },
                new UserAccount { Username = "user", Password = "123456", Role = UserRole.User }
            });
        }
    }

    public async Task<List<MonitoringPoint>> GetPointsAsync()
    {
        await InitializeAsync();
        return await _db.Table<MonitoringPoint>().OrderBy(x => x.Id).ToListAsync();
    }

    public async Task<MonitoringPoint?> GetPointAsync(int pointId)
    {
        await InitializeAsync();
        return await _db.Table<MonitoringPoint>().Where(x => x.Id == pointId).FirstOrDefaultAsync();
    }

    public async Task<bool> PointNameExistsAsync(string name, int? excludePointId = null)
    {
        await InitializeAsync();

        var normalized = name.Trim();
        var points = await _db.Table<MonitoringPoint>().ToListAsync();
        return points.Any(point =>
            point.Id != excludePointId &&
            string.Equals(point.Name.Trim(), normalized, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<MonitoringPoint> AddPointAsync(MonitoringPoint point)
    {
        await InitializeAsync();

        if (await PointNameExistsAsync(point.Name))
        {
            throw new InvalidOperationException("点位名称已存在，请使用其他名称。");
        }

        point.Name = point.Name.Trim();
        await _db.InsertAsync(point);

        var insertedPoint = await _db.Table<MonitoringPoint>().OrderByDescending(x => x.Id).FirstAsync();
        await EnsureThresholdForPointAsync(insertedPoint.Id);
        return insertedPoint;
    }

    public async Task<bool> UpdatePointAsync(MonitoringPoint point)
    {
        await InitializeAsync();

        if (await PointNameExistsAsync(point.Name, point.Id))
        {
            return false;
        }

        point.Name = point.Name.Trim();
        await _db.UpdateAsync(point);
        await EnsureThresholdForPointAsync(point.Id);
        return true;
    }

    public async Task<ThresholdSetting> GetThresholdAsync(int pointId)
    {
        await InitializeAsync();
        var setting = await _db.Table<ThresholdSetting>().Where(x => x.PointId == pointId).FirstOrDefaultAsync();
        if (setting is not null)
        {
            return setting;
        }

        setting = new ThresholdSetting { PointId = pointId };
        await _db.InsertAsync(setting);
        return setting;
    }

    public async Task SaveThresholdAsync(ThresholdSetting setting)
    {
        await InitializeAsync();
        if (setting.Id == 0)
        {
            await _db.InsertAsync(setting);
            return;
        }

        await _db.UpdateAsync(setting);
    }

    public async Task<List<UserAccount>> GetUsersAsync()
    {
        await InitializeAsync();
        var users = await _db.Table<UserAccount>().ToListAsync();
        return users.OrderBy(x => x.Role).ThenBy(x => x.Username).ToList();
    }

    public async Task<UserAccount?> GetUserAsync(string username)
    {
        await InitializeAsync();
        return await _db.Table<UserAccount>().Where(x => x.Username == username).FirstOrDefaultAsync();
    }

    public async Task<bool> AddUserAsync(UserAccount user)
    {
        await InitializeAsync();

        var normalized = user.Username.Trim();
        var users = await _db.Table<UserAccount>().ToListAsync();
        var exists = users.Any(x => string.Equals(x.Username.Trim(), normalized, StringComparison.OrdinalIgnoreCase));
        if (exists)
        {
            return false;
        }

        user.Username = normalized;
        await _db.InsertAsync(user);
        return true;
    }

    public async Task AddReadingAsync(SensorReading reading)
    {
        await InitializeAsync();
        await _db.InsertAsync(reading);
    }

    public async Task<bool> MarkLatestAlarmHandledAsync(int pointId, string handledBy, DateTime handledAt)
    {
        await InitializeAsync();

        var row = await _db.Table<SensorReading>()
            .Where(x => x.PointId == pointId && x.AlarmLevel == AlarmLevel.Alarm)
            .OrderByDescending(x => x.Timestamp)
            .FirstOrDefaultAsync();

        if (row is null)
        {
            return false;
        }

        row.HandledBy = handledBy.Trim();
        row.HandledAt = handledAt;
        await _db.UpdateAsync(row);
        return true;
    }

    public async Task<List<SensorReading>> QueryReadingsAsync(DateTime start, DateTime end, int? pointId = null)
    {
        await InitializeAsync();
        var query = _db.Table<SensorReading>().Where(x => x.Timestamp >= start && x.Timestamp <= end);
        if (pointId.HasValue)
        {
            query = query.Where(x => x.PointId == pointId.Value);
        }

        return await query.OrderByDescending(x => x.Timestamp).ToListAsync();
    }

    public async Task<int> MarkAsSyncedAsync(IEnumerable<int> ids)
    {
        await InitializeAsync();
        var updated = 0;
        foreach (var id in ids)
        {
            var row = await _db.FindAsync<SensorReading>(id);
            if (row is null)
            {
                continue;
            }

            row.Synced = true;
            updated += await _db.UpdateAsync(row);
        }

        return updated;
    }

    public async Task AddAuditLogAsync(AuditLog log)
    {
        await InitializeAsync();
        await _db.InsertAsync(log);
    }

    public async Task<List<AuditLog>> GetAuditLogsAsync(int take = 200)
    {
        await InitializeAsync();
        return await _db.Table<AuditLog>().OrderByDescending(x => x.Timestamp).Take(take).ToListAsync();
    }

    private async Task EnsureThresholdForPointAsync(int pointId)
    {
        var existing = await _db.Table<ThresholdSetting>().Where(x => x.PointId == pointId).FirstOrDefaultAsync();
        if (existing is not null)
        {
            return;
        }

        await _db.InsertAsync(new ThresholdSetting { PointId = pointId });
    }
}
