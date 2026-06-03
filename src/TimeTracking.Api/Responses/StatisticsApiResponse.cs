namespace TimeTracking.Api.Responses;

public class StatisticsApiResponse
{
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public IReadOnlyCollection<UserStatisticsApiResponse> Items { get; set; } = Array.Empty<UserStatisticsApiResponse>();
}
