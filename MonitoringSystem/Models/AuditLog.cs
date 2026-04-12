using SQLite;

namespace MonitoringSystem.Models;

// 对关键管理操作留痕，便于事后追溯。
[Table("audit_logs")]
public class AuditLog
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    [Indexed]
    public int? UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}


