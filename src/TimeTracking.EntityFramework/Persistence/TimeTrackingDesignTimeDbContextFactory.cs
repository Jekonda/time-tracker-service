using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TimeTracking.EntityFramework.Persistence;

public class TimeTrackingDesignTimeDbContextFactory : IDesignTimeDbContextFactory<TimeTrackingDbContext>
{
    public TimeTrackingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("TIMETRACKING_DESIGN_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=time_tracking;Username=time_tracking;Password=time_tracking";

        var options = new DbContextOptionsBuilder<TimeTrackingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new TimeTrackingDbContext(options);
    }
}

