namespace TimeTracking.Api.Responses;

public class WorkExclusionApiResponse
{
    public long UserId { get; set; }
    public string TypeExclusion { get; set; } = string.Empty;
    public DateTimeOffset StartDatetime { get; set; }
    public DateTimeOffset EndDatetime { get; set; }
}
