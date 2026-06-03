namespace TimeTracking.Api.Responses;

public class WorkExclusionListApiResponse
{
    public long UserId { get; set; }
    public IReadOnlyCollection<WorkExclusionApiResponse> Exclusions { get; set; } = Array.Empty<WorkExclusionApiResponse>();
}
