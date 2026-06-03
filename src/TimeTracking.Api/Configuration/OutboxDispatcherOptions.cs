namespace TimeTracking.Api.Configuration;

public class OutboxDispatcherOptions
{
    public int BatchSize { get; set; } = 25;
    public int MaxRetries { get; set; } = 10;
    public int PollIntervalSeconds { get; set; } = 5;
}

