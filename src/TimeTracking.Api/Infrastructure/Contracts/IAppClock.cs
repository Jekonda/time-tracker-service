namespace TimeTracking.Api.Infrastructure.Contracts;

public interface IAppClock
{
    DateTimeOffset UtcNow { get; }
}
