namespace TimeTracking.EntityFramework.Models;

public class WorkScheduleEntity
{
    public long UserId { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public List<DayOfWeek> Days { get; set; } = [];
    public bool FreeSchedule { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
