namespace TimeTracking.Api.Responses;

public class HistoryApiResponse
{
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public IReadOnlyCollection<HistoryItemApiResponse> Items { get; set; } = Array.Empty<HistoryItemApiResponse>();
}
