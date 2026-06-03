using Microsoft.EntityFrameworkCore;
using TimeTracking.EntityFramework.Models;

namespace TimeTracking.EntityFramework.Persistence;

public class TimeTrackingDbContext : DbContext
{
    public TimeTrackingDbContext(DbContextOptions<TimeTrackingDbContext> options) : base(options)
    {
    }

    public DbSet<EmployeeCardEntity> Cards { get; set; }
    public DbSet<AttendanceRecordEntity> AttendanceRecords { get; set; }
    public DbSet<WorkScheduleEntity> WorkSchedules { get; set; }
    public DbSet<WorkExclusionEntity> WorkExclusions { get; set; }
    public DbSet<OutboxMessageEntity> OutboxMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TimeTrackingDbContext).Assembly);
    }
}
