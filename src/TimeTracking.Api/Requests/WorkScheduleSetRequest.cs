namespace TimeTracking.Api.Requests;

public class WorkScheduleSetRequest
{
    public long? UserId { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public IReadOnlyCollection<int>? Days { get; set; }
    public bool? FreeSchedule { get; set; }
}
