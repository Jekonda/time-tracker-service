namespace TimeTracking.Api.Responses;

public class WorkExclusionListResponse
{
    public long UserId { get; set; }
    public IReadOnlyCollection<WorkExclusionResponse> Exclusions { get; set; } = Array.Empty<WorkExclusionResponse>();
}
