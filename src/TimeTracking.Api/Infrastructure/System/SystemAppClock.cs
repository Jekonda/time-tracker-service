using TimeTracking.Api.Infrastructure.Contracts;

namespace TimeTracking.Api.Infrastructure.System;

public class SystemAppClock : IAppClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
