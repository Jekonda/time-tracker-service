using Microsoft.EntityFrameworkCore;
using TimeTracking.Api.Models;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.EntityFramework.Models;
using TimeTracking.EntityFramework.Persistence;

namespace TimeTracking.Api.Repositories;

public class WorkScheduleRepository : IWorkScheduleRepository
{
    private readonly TimeTrackingDbContext _dbContext;

    public WorkScheduleRepository(TimeTrackingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WorkSchedule?> GetByUserAsync(long userId, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.WorkSchedules.AsNoTracking().FirstOrDefaultAsync(schedule => schedule.UserId == userId, cancellationToken);
        return entity is null ? null : ToContract(entity);
    }

    public async Task<WorkSchedule> UpsertAsync(WorkSchedule schedule, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.WorkSchedules.FirstOrDefaultAsync(item => item.UserId == schedule.UserId, cancellationToken);
        if (entity is null)
        {
            entity = ToEntity(schedule);
            _dbContext.WorkSchedules.Add(entity);
        }
        else
        {
            entity.StartTime = schedule.StartTime;
            entity.EndTime = schedule.EndTime;
            entity.Days = schedule.Days;
            entity.FreeSchedule = schedule.FreeSchedule;
            entity.UpdatedAt = schedule.UpdatedAt;
        }

        return ToContract(entity);
    }

    private static WorkSchedule ToContract(WorkScheduleEntity entity) =>
        new()
        {
            UserId = entity.UserId,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            Days = entity.Days,
            FreeSchedule = entity.FreeSchedule,
            UpdatedAt = entity.UpdatedAt
        };

    private static WorkScheduleEntity ToEntity(WorkSchedule schedule) =>
        new()
        {
            UserId = schedule.UserId,
            StartTime = schedule.StartTime,
            EndTime = schedule.EndTime,
            Days = schedule.Days,
            FreeSchedule = schedule.FreeSchedule,
            UpdatedAt = schedule.UpdatedAt
        };
}
