namespace TimeTracking.EntityFramework.Models;

public class AttendanceRecordEntity
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string CardUid { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public DateTimeOffset CheckInAt { get; set; }
    public DateTimeOffset? CheckOutAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
