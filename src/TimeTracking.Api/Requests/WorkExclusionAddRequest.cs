namespace TimeTracking.Api.Requests;

public class WorkExclusionAddRequest
{
    public long? UserId { get; set; }
    public string? TypeExclusion { get; set; }
    public DateTimeOffset? StartDatetime { get; set; }
    public DateTimeOffset? EndDatetime { get; set; }
}
