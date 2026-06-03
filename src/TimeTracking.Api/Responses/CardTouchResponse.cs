namespace TimeTracking.Api.Responses;

public class CardTouchResponse
{
    public string CardUid { get; set; } = string.Empty;
    public long UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public DateTimeOffset CheckInAt { get; set; }
    public DateTimeOffset? CheckOutAt { get; set; }
}
