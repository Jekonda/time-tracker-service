namespace TimeTracking.Api.Models;

internal class AttendanceCounters
{
    public static AttendanceCounters Empty { get; } = new();

    public int LateWithoutReason { get; set; }
    public int LateWithReason { get; set; }
    public int EarlyDepartureWithoutReason { get; set; }
    public int EarlyDepartureWithReason { get; set; }
}
