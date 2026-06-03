namespace TimeTracking.Api.Responses;

public class UserStatisticsApiResponse
{
    public long UserId { get; set; }
    public long ExpectedWorkMinutes { get; set; }
    public long WorkedMinutes { get; set; }
    public long MissingWorkMinutes { get; set; }
    public int LateWithoutReason { get; set; }
    public int LateWithReason { get; set; }
    public int EarlyDepartureWithoutReason { get; set; }
    public int EarlyDepartureWithReason { get; set; }
}
