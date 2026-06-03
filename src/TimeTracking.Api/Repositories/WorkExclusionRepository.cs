using Microsoft.EntityFrameworkCore;
using TimeTracking.Api.Enums;
using TimeTracking.Api.Models;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.EntityFramework.Models;
using TimeTracking.EntityFramework.Persistence;

namespace TimeTracking.Api.Repositories;

public class WorkExclusionRepository : IWorkExclusionRepository
{
    private readonly TimeTrackingDbContext _dbContext;

    public WorkExclusionRepository(TimeTrackingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(WorkExclusion exclusion, CancellationToken cancellationToken)
    {
        _dbContext.WorkExclusions.Add(ToEntity(exclusion));
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<WorkExclusion>> GetByUserAsync(long userId, CancellationToken cancellationToken)
    {
        var entities = await _dbContext.WorkExclusions
            .AsNoTracking()
            .Where(exclusion => exclusion.UserId == userId)
            .OrderByDescending(exclusion => exclusion.StartAt)
            .ToListAsync(cancellationToken);

        return entities.Select(ToContract).ToArray();
    }

    public async Task<IReadOnlyList<WorkExclusion>> GetByUsersAsync(
        IReadOnlyCollection<long> userIds,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken)
    {
        var entities = await _dbContext.WorkExclusions
            .AsNoTracking()
            .Where(exclusion =>
                userIds.Contains(exclusion.UserId) &&
                exclusion.EndAt >= fromUtc &&
                exclusion.StartAt <= toUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(ToContract).ToArray();
    }

    private static WorkExclusion ToContract(WorkExclusionEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            Type = ToExclusionType(entity.Type),
            StartAt = entity.StartAt,
            EndAt = entity.EndAt,
            CreatedAt = entity.CreatedAt
        };

    private static WorkExclusionEntity ToEntity(WorkExclusion exclusion) =>
        new()
        {
            Id = exclusion.Id,
            UserId = exclusion.UserId,
            Type = exclusion.Type.ToString(),
            StartAt = exclusion.StartAt,
            EndAt = exclusion.EndAt,
            CreatedAt = exclusion.CreatedAt
        };

    private static ExclusionType ToExclusionType(string type) =>
        Enum.Parse<ExclusionType>(type, ignoreCase: true);
}
