namespace TimeTracking.Api.Responses;

public class StatisticsResponse
{
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public IReadOnlyCollection<UserStatisticsResponse> Items { get; set; } = Array.Empty<UserStatisticsResponse>();
}
