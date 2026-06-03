namespace TimeTracking.Api.Responses;

public class WorkScheduleApiResponse
{
    public long UserId { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public IReadOnlyCollection<int> Days { get; set; } = Array.Empty<int>();
    public bool FreeSchedule { get; set; }
}
