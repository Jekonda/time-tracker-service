namespace TimeTracking.Api.Responses;

public class CardListByUserResponse
{
    public long UserId { get; set; }
    public IReadOnlyCollection<string> CardUids { get; set; } = Array.Empty<string>();
}
