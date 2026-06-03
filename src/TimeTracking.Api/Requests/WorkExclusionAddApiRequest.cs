namespace TimeTracking.Api.Requests;

public class WorkExclusionAddApiRequest
{
    public long? UserId { get; set; }
    public string? TypeExclusion { get; set; }
    public DateTimeOffset? StartDatetime { get; set; }
    public DateTimeOffset? EndDatetime { get; set; }
}
