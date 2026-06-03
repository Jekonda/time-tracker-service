namespace TimeTracking.Api.Responses;

public class HistoryResponse
{
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public IReadOnlyCollection<HistoryItemResponse> Items { get; set; } = Array.Empty<HistoryItemResponse>();
}
