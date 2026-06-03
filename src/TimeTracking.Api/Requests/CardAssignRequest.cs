namespace TimeTracking.Api.Requests;

public class CardAssignRequest
{
    public long? UserId { get; set; }
    public string? CardUid { get; set; }
}
