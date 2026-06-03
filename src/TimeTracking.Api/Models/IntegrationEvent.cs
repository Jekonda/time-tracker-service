namespace TimeTracking.Api.Models;

public class IntegrationEvent
{
    public string EventType { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public object Payload { get; set; } = new();
}
