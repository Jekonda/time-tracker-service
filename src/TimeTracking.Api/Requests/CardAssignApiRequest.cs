namespace TimeTracking.Api.Requests;

public class CardAssignApiRequest
{
    public long? UserId { get; set; }
    public string? CardUid { get; set; }
}
