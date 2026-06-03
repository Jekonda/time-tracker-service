namespace TimeTracking.Api.Models;

public class WorkSchedule
{
    public long UserId { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public List<DayOfWeek> Days { get; set; } = [];
    public bool FreeSchedule { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public TimeSpan DailyExpectedDuration =>
        EndTime.ToTimeSpan() > StartTime.ToTimeSpan()
            ? EndTime.ToTimeSpan() - StartTime.ToTimeSpan()
            : TimeSpan.Zero;
}
