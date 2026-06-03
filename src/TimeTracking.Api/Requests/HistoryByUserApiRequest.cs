using TimeTracking.Api.Enums;

namespace TimeTracking.Api.Requests;

public class HistoryByUserApiRequest
{
    public long? UserId { get; set; }
    public PeriodType? Period { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
    public int? Limit { get; set; }
}
