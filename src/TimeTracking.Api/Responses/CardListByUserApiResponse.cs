namespace TimeTracking.Api.Responses;

public class CardListByUserApiResponse
{
    public long UserId { get; set; }
    public IReadOnlyCollection<string> CardUids { get; set; } = Array.Empty<string>();
}
