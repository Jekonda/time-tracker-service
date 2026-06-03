using TimeTracking.Api.Models;

namespace TimeTracking.Api.Repositories.Contracts;

public interface IWorkExclusionRepository
{
    Task AddAsync(WorkExclusion exclusion, CancellationToken cancellationToken);
    Task<IReadOnlyList<WorkExclusion>> GetByUserAsync(long userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<WorkExclusion>> GetByUsersAsync(IReadOnlyCollection<long> userIds, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken);
}
