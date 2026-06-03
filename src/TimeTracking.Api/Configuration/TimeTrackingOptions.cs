namespace TimeTracking.Api.Configuration;

public class TimeTrackingOptions
{
    public string TimeZoneId { get; set; } = "UTC";
    public string DefaultStatisticsPeriod { get; set; } = "month";
    public int MaxLimit { get; set; } = 500;
    public bool AllowMultipleSessionsPerDay { get; set; }
    public int AllowedArrivalGraceMinutes { get; set; }
    public int AllowedDepartureGraceMinutes { get; set; }
}
