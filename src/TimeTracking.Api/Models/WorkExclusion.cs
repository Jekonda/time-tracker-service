using TimeTracking.Api.Enums;

namespace TimeTracking.Api.Models;

public class WorkExclusion
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public ExclusionType Type { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
