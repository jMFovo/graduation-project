using SQLite;

namespace MonitoringSystem.Models;

// 描述某个用户在指定时间段内的值班安排。
[Table("duty_schedules")]
public sealed class DutySchedule
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    [Indexed]
    public int PointId { get; set; }

    public string PointName { get; set; } = string.Empty;

    public string ShiftName { get; set; } = string.Empty;

    [Indexed]
    public DateTime StartTime { get; set; }

    [Indexed]
    public DateTime EndTime { get; set; }

    public bool IsEnabled { get; set; } = true;

    public string Remark { get; set; } = string.Empty;

    public string DisplayText => $"{Username} | {PointName} | {ShiftName} | {StartTime:MM-dd HH:mm} - {EndTime:MM-dd HH:mm}";
}


