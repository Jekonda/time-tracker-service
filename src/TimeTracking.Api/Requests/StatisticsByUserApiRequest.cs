using TimeTracking.Api.Enums;

namespace TimeTracking.Api.Requests;

public class StatisticsByUserApiRequest
{
    public long? UserId { get; set; }
    public PeriodType? Period { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
}
