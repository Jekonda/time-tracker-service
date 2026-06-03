namespace TimeTracking.EntityFramework.Models;

public class EmployeeCardEntity
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string CardUid { get; set; } = string.Empty;
    public DateTimeOffset AssignedAt { get; set; }
}
