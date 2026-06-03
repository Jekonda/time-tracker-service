using TimeTracking.Api.Models;

namespace TimeTracking.Api.Repositories.Contracts;

public interface IWorkScheduleRepository
{
    Task<WorkSchedule?> GetByUserAsync(long userId, CancellationToken cancellationToken);
    Task<WorkSchedule> UpsertAsync(WorkSchedule schedule, CancellationToken cancellationToken);
}
