using SQLite;

namespace MonitoringSystem.Models;

[Table("duty_schedules")]
public sealed class DutySchedule
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string ShiftName { get; set; } = string.Empty;

    [Indexed]
    public DateTime StartTime { get; set; }

    [Indexed]
    public DateTime EndTime { get; set; }

    public bool IsEnabled { get; set; } = true;

    public string Remark { get; set; } = string.Empty;

    public string DisplayText => $"{Username} | {ShiftName} | {StartTime:MM-dd HH:mm} - {EndTime:MM-dd HH:mm}";
}
