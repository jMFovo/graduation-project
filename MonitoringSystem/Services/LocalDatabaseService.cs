using MonitoringSystem.Models;
using SQLite;

namespace MonitoringSystem.Services;

// 封装本地 SQLite 访问，统一管理强约束表结构、查询与业务落库。
// 本项目没有把 SQLite 操作散落在各个页面，而是通过该服务统一管理：
// 1. 建库建表和主外键约束；
// 2. 用户、点位、阈值、采样、报警、值班、交接班、审计日志的增删改查；
// 3. 报警生命周期状态同步到历史采样记录中，便于后续责任追踪。
public class LocalDatabaseService : ILocalDatabaseService
{
    // 数据库结构版本号。当前版本不兼容旧结构，版本不一致时直接重建强约束数据库。
    private const int CurrentSchemaVersion = 2;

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

        // SQLite 默认不一定启用外键检查，必须显式打开，主外键约束才会真正生效。
        await _db.ExecuteAsync("PRAGMA foreign_keys = ON;");
        var schemaVersion = await _db.ExecuteScalarAsync<int>("PRAGMA user_version;");
        if (schemaVersion != CurrentSchemaVersion)
        {
            await RebuildDatabaseAsync();
        }

        _initialized = true;
    }

    public async Task EnsureSeedDataAsync()
    {
        await InitializeAsync();

        // 默认点位用于首次运行和答辩演示，后续可在点位管理中继续新增或修改。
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
            var insertedPoint = await _db.Table<MonitoringPoint>()
                .OrderByDescending(x => x.Id)
                .FirstAsync();

            await _db.InsertAsync(new ThresholdSetting { PointId = insertedPoint.Id });
        }

        // 默认账号只在空库时创建；密码仍然通过 PasswordSecurity 生成哈希和盐值。
        var userCount = await _db.Table<UserAccount>().CountAsync();
        if (userCount == 0)
        {
            var admin = CreateHashedUser("admin", "123456", UserRole.Admin);
            var user = CreateHashedUser("user", "123456", UserRole.User);
            admin.CanDuty = true;
            admin.DutyGroup = "默认班组";
            await _db.InsertAllAsync(new[] { admin, user });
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

        var insertedPoint = await _db.Table<MonitoringPoint>()
            .OrderByDescending(x => x.Id)
            .FirstAsync();

        // 新增点位后立即生成一条默认阈值配置，保证“一个点位对应一套阈值”。
        await _db.InsertAsync(new ThresholdSetting { PointId = insertedPoint.Id });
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
        return true;
    }

    public async Task<ThresholdSetting> GetThresholdAsync(int pointId)
    {
        await InitializeAsync();
        var setting = await _db.Table<ThresholdSetting>()
            .Where(x => x.PointId == pointId)
            .FirstOrDefaultAsync();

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

    public async Task<List<UserAccount>> GetDutyUsersAsync()
    {
        await InitializeAsync();
        var users = await _db.Table<UserAccount>().Where(x => x.CanDuty).ToListAsync();
        return users.OrderBy(x => x.DutyGroup).ThenBy(x => x.Username).ToList();
    }

    public async Task<UserAccount?> GetUserAsync(string username)
    {
        await InitializeAsync();
        var normalized = username.Trim();
        var users = await _db.Table<UserAccount>().ToListAsync();
        return users.FirstOrDefault(x => string.Equals(x.Username.Trim(), normalized, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<bool> AddUserAsync(string username, string password, UserRole role)
    {
        await InitializeAsync();

        var normalized = username.Trim();
        var users = await _db.Table<UserAccount>().ToListAsync();
        var exists = users.Any(x => string.Equals(x.Username.Trim(), normalized, StringComparison.OrdinalIgnoreCase));
        if (exists)
        {
            return false;
        }

        var (hash, salt) = PasswordSecurity.HashPassword(password);
        await _db.InsertAsync(new UserAccount
        {
            Username = normalized,
            PasswordHash = hash,
            PasswordSalt = salt,
            Role = role
        });

        return true;
    }

    public async Task<bool> UpdateUserDutyInfoAsync(int userId, bool canDuty, string phone, string dutyGroup)
    {
        await InitializeAsync();
        var user = await _db.FindAsync<UserAccount>(userId);
        if (user is null)
        {
            return false;
        }

        user.CanDuty = canDuty;
        user.Phone = phone.Trim();
        user.DutyGroup = dutyGroup.Trim();
        await _db.UpdateAsync(user);
        return true;
    }

    public async Task<List<DutySchedule>> GetDutySchedulesAsync(DateTime? date = null)
    {
        await InitializeAsync();

        if (!date.HasValue)
        {
            return await _db.Table<DutySchedule>()
                .OrderByDescending(x => x.StartTime)
                .ToListAsync();
        }

        var dayStart = date.Value.Date;
        var dayEnd = dayStart.AddDays(1).AddTicks(-1);
        return await _db.Table<DutySchedule>()
            .Where(x => x.EndTime >= dayStart && x.StartTime <= dayEnd)
            .OrderBy(x => x.StartTime)
            .ToListAsync();
    }

    public async Task<List<DutySchedule>> GetCurrentDutySchedulesAsync(DateTime at)
    {
        await InitializeAsync();
        return await _db.Table<DutySchedule>()
            .Where(x => x.IsEnabled && x.StartTime <= at && x.EndTime >= at)
            .OrderBy(x => x.PointId)
            .ThenBy(x => x.StartTime)
            .ToListAsync();
    }

    public async Task<DutySchedule?> GetCurrentDutyScheduleAsync(DateTime at, int? pointId = null)
    {
        await InitializeAsync();

        var query = _db.Table<DutySchedule>()
            .Where(x => x.IsEnabled && x.StartTime <= at && x.EndTime >= at);

        if (pointId.HasValue)
        {
            query = query.Where(x => x.PointId == pointId.Value);
        }

        return await query.OrderBy(x => x.StartTime).FirstOrDefaultAsync();
    }

    public async Task SaveDutyScheduleAsync(DutySchedule schedule)
    {
        await InitializeAsync();

        schedule.Username = schedule.Username.Trim();
        schedule.PointName = schedule.PointName.Trim();
        schedule.ShiftName = schedule.ShiftName.Trim();
        schedule.Remark = schedule.Remark.Trim();

        if (schedule.Id == 0)
        {
            await _db.InsertAsync(schedule);
            return;
        }

        await _db.UpdateAsync(schedule);
    }

    public async Task<bool> DeleteDutyScheduleAsync(int scheduleId)
    {
        await InitializeAsync();
        return await _db.DeleteAsync<DutySchedule>(scheduleId) > 0;
    }

    public async Task<List<HandoverRecord>> GetHandoverRecordsAsync(int take = 50)
    {
        await InitializeAsync();
        return await _db.Table<HandoverRecord>()
            .OrderByDescending(x => x.HandoverTime)
            .Take(take)
            .ToListAsync();
    }

    public async Task SaveHandoverRecordAsync(HandoverRecord record)
    {
        await InitializeAsync();
        record.FromUsername = record.FromUsername.Trim();
        record.ToUsername = record.ToUsername.Trim();
        record.PointName = record.PointName.Trim();
        record.Remark = record.Remark.Trim();
        await _db.InsertAsync(record);
    }

    public async Task AddReadingAsync(SensorReading reading)
    {
        await InitializeAsync();
        await _db.InsertAsync(reading);
    }

    public async Task<AlarmRecord?> GetActiveAlarmAsync(int pointId)
    {
        await InitializeAsync();
        return await _db.Table<AlarmRecord>()
            .Where(x => x.PointId == pointId && x.Status != AlarmRecordStatus.Recovered)
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<List<AlarmRecord>> GetActiveAlarmsAsync()
    {
        await InitializeAsync();
        return await _db.Table<AlarmRecord>()
            .Where(x => x.Status != AlarmRecordStatus.Recovered)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync();
    }

    public async Task<AlarmRecord> UpsertActiveAlarmAsync(int pointId, string pointName, DateTime timestamp, double temperature, double humidity)
    {
        await InitializeAsync();

        // 同一个点位在未恢复前只维护一条活动报警事件。
        // 如果报警持续存在，就更新时间和最大最小值；如果不存在，则创建新事件。
        var record = await GetActiveAlarmAsync(pointId);
        if (record is null)
        {
            record = new AlarmRecord
            {
                PointId = pointId,
                PointName = pointName,
                StartedAt = timestamp,
                LastAlarmAt = timestamp,
                Status = AlarmRecordStatus.Unhandled,
                MinTemperature = temperature,
                MaxTemperature = temperature,
                MinHumidity = humidity,
                MaxHumidity = humidity
            };

            await _db.InsertAsync(record);
            return await _db.Table<AlarmRecord>().OrderByDescending(x => x.Id).FirstAsync();
        }

        record.PointName = pointName;
        record.LastAlarmAt = timestamp;
        record.MinTemperature = Math.Min(record.MinTemperature, temperature);
        record.MaxTemperature = Math.Max(record.MaxTemperature, temperature);
        record.MinHumidity = Math.Min(record.MinHumidity, humidity);
        record.MaxHumidity = Math.Max(record.MaxHumidity, humidity);
        await _db.UpdateAsync(record);
        return record;
    }

    public async Task<bool> AssignActiveAlarmAsync(int pointId, int? assignedUserId, string assignedUsername, DateTime assignedAt, DateTime? responseDeadline, DateTime? resolveDeadline)
    {
        await InitializeAsync();
        var record = await GetActiveAlarmAsync(pointId);
        if (record is null)
        {
            return false;
        }

        record.AssignedUserId = assignedUserId;
        record.AssignedUsername = assignedUsername.Trim();
        record.AssignedAt = assignedAt;
        record.ResponseDeadline = responseDeadline;
        record.ResolveDeadline = resolveDeadline;
        // 分派时不能直接认为“及时响应/及时解除”，只有确认和解除动作发生后才计算是否及时。
        record.RespondedInTime = false;
        record.ResolvedInTime = false;
        await _db.UpdateAsync(record);
        return true;
    }

    public async Task<int> TransferActiveAlarmsAsync(int pointId, int fromUserId, string fromUsername, int toUserId, string toUsername, DateTime assignedAt, DateTime? responseDeadline, DateTime? resolveDeadline)
    {
        await InitializeAsync();

        var records = await _db.Table<AlarmRecord>()
            .Where(x => x.Status != AlarmRecordStatus.Recovered
                     && x.PointId == pointId
                     && x.AssignedUserId == fromUserId
                     && x.AssignedUsername == fromUsername)
            .ToListAsync();

        foreach (var record in records)
        {
            record.AssignedUserId = toUserId;
            record.AssignedUsername = toUsername.Trim();
            record.AssignedAt = assignedAt;
            record.ResponseDeadline = responseDeadline;
            record.ResolveDeadline = resolveDeadline;
            record.RespondedInTime = false;
            record.ResolvedInTime = false;
            await _db.UpdateAsync(record);
        }

        return records.Count;
    }

    public async Task<bool> ConfirmActiveAlarmAsync(int pointId, int? handledByUserId, string handledBy, DateTime handledAt)
    {
        await InitializeAsync();
        var record = await GetActiveAlarmAsync(pointId);
        if (record is null)
        {
            return false;
        }

        record.Status = AlarmRecordStatus.Acknowledged;
        record.ConfirmedByUserId = handledByUserId;
        record.ConfirmedBy = handledBy.Trim();
        record.ConfirmedAt = handledAt;
        if (record.ResponseDeadline.HasValue)
        {
            // 是否及时响应以“确认报警时间”和响应时限比较得出。
            record.RespondedInTime = handledAt <= record.ResponseDeadline.Value;
        }

        await _db.UpdateAsync(record);
        await UpdateReadingsForAlarmRecordAsync(record.Id, reading =>
        {
            reading.AlarmRecordStatus = AlarmRecordStatus.Acknowledged;
            reading.HandledByUserId = record.ConfirmedByUserId;
            reading.HandledBy = record.ConfirmedBy;
            reading.HandledAt = handledAt;
        });
        return true;
    }

    public async Task<bool> ClearActiveAlarmAsync(int pointId, int? clearedByUserId, string clearedBy, DateTime clearedAt)
    {
        await InitializeAsync();
        var record = await GetActiveAlarmAsync(pointId);
        if (record is null)
        {
            return false;
        }

        record.ClearedByUserId = clearedByUserId;
        record.ClearedBy = clearedBy.Trim();
        record.ClearedAt = clearedAt;
        if (record.ResolveDeadline.HasValue)
        {
            // 是否及时解除以“解除报警时间”和解除时限比较得出。
            record.ResolvedInTime = clearedAt <= record.ResolveDeadline.Value;
        }

        await _db.UpdateAsync(record);
        await UpdateReadingsForAlarmRecordAsync(record.Id, reading =>
        {
            reading.ClearedByUserId = record.ClearedByUserId;
            reading.ClearedBy = record.ClearedBy;
            reading.ClearedAt = clearedAt;
        });
        return true;
    }

    public async Task<AlarmRecord?> RecoverActiveAlarmAsync(int pointId, DateTime recoveredAt)
    {
        await InitializeAsync();
        var record = await GetActiveAlarmAsync(pointId);
        if (record is null)
        {
            return null;
        }

        // 恢复由系统自动判断：点位状态回到非报警后，报警事件进入已恢复状态。
        record.Status = AlarmRecordStatus.Recovered;
        record.RecoveredAt = recoveredAt;
        await _db.UpdateAsync(record);
        await UpdateReadingsForAlarmRecordAsync(record.Id, reading =>
        {
            reading.AlarmRecordStatus = AlarmRecordStatus.Recovered;
            reading.RecoveredAt = recoveredAt;
            if (reading.HandledAt == null && !string.IsNullOrWhiteSpace(record.ConfirmedBy))
            {
                reading.HandledByUserId = record.ConfirmedByUserId;
                reading.HandledBy = record.ConfirmedBy;
                reading.HandledAt = record.ConfirmedAt;
            }

            if (reading.ClearedAt == null && !string.IsNullOrWhiteSpace(record.ClearedBy))
            {
                reading.ClearedByUserId = record.ClearedByUserId;
                reading.ClearedBy = record.ClearedBy;
                reading.ClearedAt = record.ClearedAt;
            }
        });
        return record;
    }

    public async Task<List<AlarmRecord>> QueryAlarmRecordsAsync(DateTime start, DateTime end, int? pointId = null)
    {
        await InitializeAsync();
        var records = await _db.Table<AlarmRecord>().ToListAsync();
        var filtered = records
            .Where(x => x.StartedAt <= end && (x.RecoveredAt ?? x.LastAlarmAt) >= start);

        if (pointId.HasValue)
        {
            filtered = filtered.Where(x => x.PointId == pointId.Value);
        }

        return filtered.OrderByDescending(x => x.StartedAt).ToList();
    }

    public async Task<Dictionary<int, int>> GetAlarmCountByPointAsync(DateTime start, DateTime end)
    {
        await InitializeAsync();
        var alarms = await _db.Table<AlarmRecord>()
            .Where(x => x.StartedAt >= start && x.StartedAt <= end)
            .ToListAsync();

        return alarms
            .GroupBy(x => x.PointId)
            .ToDictionary(group => group.Key, group => group.Count());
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
        log.Username = log.Username.Trim();
        log.Action = log.Action.Trim();
        log.Detail = log.Detail.Trim();
        await _db.InsertAsync(log);
    }

    public async Task<List<AuditLog>> GetAuditLogsAsync(int take = 200)
    {
        await InitializeAsync();
        return await _db.Table<AuditLog>()
            .OrderByDescending(x => x.Timestamp)
            .Take(take)
            .ToListAsync();
    }

    private static UserAccount CreateHashedUser(string username, string password, UserRole role)
    {
        var (hash, salt) = PasswordSecurity.HashPassword(password);
        return new UserAccount
        {
            Username = username,
            PasswordHash = hash,
            PasswordSalt = salt,
            Role = role
        };
    }

    private async Task UpdateReadingsForAlarmRecordAsync(int alarmRecordId, Action<SensorReading> update)
    {
        var readings = await _db.Table<SensorReading>()
            .Where(x => x.AlarmRecordId == alarmRecordId)
            .ToListAsync();

        foreach (var reading in readings)
        {
            update(reading);
            await _db.UpdateAsync(reading);
        }
    }

    private async Task RebuildDatabaseAsync()
    {
        // 重建表结构时先关闭外键检查，否则删除存在引用关系的表会失败。
        await _db.ExecuteAsync("PRAGMA foreign_keys = OFF;");

        await _db.ExecuteAsync("DROP TABLE IF EXISTS audit_logs;");
        await _db.ExecuteAsync("DROP TABLE IF EXISTS handover_records;");
        await _db.ExecuteAsync("DROP TABLE IF EXISTS sensor_readings;");
        await _db.ExecuteAsync("DROP TABLE IF EXISTS alarm_records;");
        await _db.ExecuteAsync("DROP TABLE IF EXISTS duty_schedules;");
        await _db.ExecuteAsync("DROP TABLE IF EXISTS threshold_settings;");
        await _db.ExecuteAsync("DROP TABLE IF EXISTS monitoring_points;");
        await _db.ExecuteAsync("DROP TABLE IF EXISTS user_accounts;");

        await CreateSchemaAsync();
        await _db.ExecuteAsync($"PRAGMA user_version = {CurrentSchemaVersion};");
        await _db.ExecuteAsync("PRAGMA foreign_keys = ON;");
    }

    private async Task CreateSchemaAsync()
    {
        // 用户表：保存认证信息、角色和值班属性。密码只保存哈希与盐值。
        await _db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS user_accounts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                PasswordSalt TEXT NOT NULL,
                Role INTEGER NOT NULL,
                CanDuty INTEGER NOT NULL DEFAULT 0,
                Phone TEXT NOT NULL DEFAULT '',
                DutyGroup TEXT NOT NULL DEFAULT ''
            );
            """);

        // 点位表：保存监测点名称和 Modbus 保持寄存器地址，名称设置唯一约束。
        await _db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS monitoring_points (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE,
                TemperatureAddress INTEGER NOT NULL,
                HumidityAddress INTEGER NOT NULL
            );
            """);

        // 阈值表：PointId 唯一，保证一个点位只能对应一套阈值。
        await _db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS threshold_settings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PointId INTEGER NOT NULL UNIQUE,
                TempWarningLow REAL NOT NULL,
                TempWarningHigh REAL NOT NULL,
                TempAlarmLow REAL NOT NULL,
                TempAlarmHigh REAL NOT NULL,
                HumWarningLow REAL NOT NULL,
                HumWarningHigh REAL NOT NULL,
                HumAlarmLow REAL NOT NULL,
                HumAlarmHigh REAL NOT NULL,
                Hysteresis REAL NOT NULL,
                FOREIGN KEY(PointId) REFERENCES monitoring_points(Id) ON DELETE CASCADE
            );
            """);

        // 值班排班表：把用户、点位和时间段关联起来，用于自动责任分派。
        await _db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS duty_schedules (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                Username TEXT NOT NULL,
                PointId INTEGER NOT NULL,
                PointName TEXT NOT NULL,
                ShiftName TEXT NOT NULL,
                StartTime TEXT NOT NULL,
                EndTime TEXT NOT NULL,
                IsEnabled INTEGER NOT NULL DEFAULT 1,
                Remark TEXT NOT NULL DEFAULT '',
                FOREIGN KEY(UserId) REFERENCES user_accounts(Id) ON DELETE CASCADE,
                FOREIGN KEY(PointId) REFERENCES monitoring_points(Id) ON DELETE CASCADE
            );
            """);

        // 报警事件表：记录报警从发生、分派、确认、解除到恢复的完整生命周期。
        // 用户类外键采用 ON DELETE SET NULL，避免删除用户后破坏历史责任记录。
        await _db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS alarm_records (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PointId INTEGER NOT NULL,
                PointName TEXT NOT NULL,
                StartedAt TEXT NOT NULL,
                LastAlarmAt TEXT NOT NULL,
                ConfirmedAt TEXT NULL,
                ConfirmedByUserId INTEGER NULL,
                ConfirmedBy TEXT NOT NULL DEFAULT '',
                ClearedAt TEXT NULL,
                ClearedByUserId INTEGER NULL,
                ClearedBy TEXT NOT NULL DEFAULT '',
                RecoveredAt TEXT NULL,
                Status INTEGER NOT NULL,
                AssignedUserId INTEGER NULL,
                AssignedUsername TEXT NOT NULL DEFAULT '',
                AssignedAt TEXT NULL,
                ResponseDeadline TEXT NULL,
                ResolveDeadline TEXT NULL,
                RespondedInTime INTEGER NOT NULL DEFAULT 0,
                ResolvedInTime INTEGER NOT NULL DEFAULT 0,
                MinTemperature REAL NOT NULL,
                MaxTemperature REAL NOT NULL,
                MinHumidity REAL NOT NULL,
                MaxHumidity REAL NOT NULL,
                FOREIGN KEY(PointId) REFERENCES monitoring_points(Id) ON DELETE CASCADE,
                FOREIGN KEY(AssignedUserId) REFERENCES user_accounts(Id) ON DELETE SET NULL,
                FOREIGN KEY(ConfirmedByUserId) REFERENCES user_accounts(Id) ON DELETE SET NULL,
                FOREIGN KEY(ClearedByUserId) REFERENCES user_accounts(Id) ON DELETE SET NULL
            );
            """);

        // 采样记录表：保存每次轮询读取到的温湿度数据，并可关联对应报警事件。
        // AlarmRecordId 允许为空，因为正常和预警记录不一定产生报警事件。
        await _db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS sensor_readings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PointId INTEGER NOT NULL,
                PointName TEXT NOT NULL,
                Timestamp TEXT NOT NULL,
                Temperature REAL NOT NULL,
                Humidity REAL NOT NULL,
                AlarmLevel INTEGER NOT NULL,
                AlarmRecordId INTEGER NULL,
                AlarmRecordStatus INTEGER NOT NULL,
                HandledByUserId INTEGER NULL,
                HandledBy TEXT NOT NULL DEFAULT '',
                HandledAt TEXT NULL,
                ClearedByUserId INTEGER NULL,
                ClearedBy TEXT NOT NULL DEFAULT '',
                ClearedAt TEXT NULL,
                RecoveredAt TEXT NULL,
                Synced INTEGER NOT NULL DEFAULT 0,
                FOREIGN KEY(PointId) REFERENCES monitoring_points(Id) ON DELETE CASCADE,
                FOREIGN KEY(AlarmRecordId) REFERENCES alarm_records(Id) ON DELETE SET NULL,
                FOREIGN KEY(HandledByUserId) REFERENCES user_accounts(Id) ON DELETE SET NULL,
                FOREIGN KEY(ClearedByUserId) REFERENCES user_accounts(Id) ON DELETE SET NULL
            );
            """);

        // 交接班记录表：保存一次责任交接的双方、点位和交接时未恢复报警数量。
        // 这里使用 RESTRICT，是为了保留交接班审计证据，避免误删关联用户或点位。
        await _db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS handover_records (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FromUserId INTEGER NOT NULL,
                FromUsername TEXT NOT NULL,
                ToUserId INTEGER NOT NULL,
                ToUsername TEXT NOT NULL,
                PointId INTEGER NOT NULL,
                PointName TEXT NOT NULL,
                HandoverTime TEXT NOT NULL,
                PendingAlarmCount INTEGER NOT NULL,
                Remark TEXT NOT NULL DEFAULT '',
                FOREIGN KEY(FromUserId) REFERENCES user_accounts(Id) ON DELETE RESTRICT,
                FOREIGN KEY(ToUserId) REFERENCES user_accounts(Id) ON DELETE RESTRICT,
                FOREIGN KEY(PointId) REFERENCES monitoring_points(Id) ON DELETE RESTRICT
            );
            """);

        // 审计日志表：记录关键管理操作和报警处理操作，UserId 可为空用于保留历史。
        await _db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS audit_logs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT NOT NULL,
                UserId INTEGER NULL,
                Username TEXT NOT NULL,
                Action TEXT NOT NULL,
                Detail TEXT NOT NULL,
                FOREIGN KEY(UserId) REFERENCES user_accounts(Id) ON DELETE SET NULL
            );
            """);

        // 常用查询索引：历史页按点位和时间查，报警统计按点位/责任人查，值班按时间段查。
        await _db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_sensor_readings_point_time ON sensor_readings(PointId, Timestamp);");
        await _db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_alarm_records_point_started ON alarm_records(PointId, StartedAt);");
        await _db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_alarm_records_assigned_user ON alarm_records(AssignedUserId);");
        await _db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_duty_schedules_point_time ON duty_schedules(PointId, StartTime, EndTime);");
        await _db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_duty_schedules_user_time ON duty_schedules(UserId, StartTime, EndTime);");
        await _db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_handover_records_point_time ON handover_records(PointId, HandoverTime);");
        await _db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_audit_logs_user_time ON audit_logs(UserId, Timestamp);");
    }
}
