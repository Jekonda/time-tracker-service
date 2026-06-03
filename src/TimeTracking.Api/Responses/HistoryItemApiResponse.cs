namespace TimeTracking.Api.Responses;

public class HistoryItemApiResponse
{
    public long UserId { get; set; }
    public string CardUid { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public DateTimeOffset CheckInAt { get; set; }
    public DateTimeOffset? CheckOutAt { get; set; }
    public long WorkedMinutes { get; set; }
}
