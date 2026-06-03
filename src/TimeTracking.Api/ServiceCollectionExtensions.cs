using Microsoft.EntityFrameworkCore;
using TimeTracking.Api.Repositories;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.EntityFramework.Persistence;

namespace TimeTracking.Api;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTimeTrackingEntityFramework(
        this IServiceCollection services,
        string postgresConnectionString)
    {
        services.AddDbContext<TimeTrackingDbContext>(options =>
            options.UseNpgsql(postgresConnectionString));

        services.AddScoped<ICardRepository, CardRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<IWorkScheduleRepository, WorkScheduleRepository>();
        services.AddScoped<IWorkExclusionRepository, WorkExclusionRepository>();
        services.AddScoped<IOutboxMessageRepository, OutboxMessageRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
