using Microsoft.EntityFrameworkCore;
using TimeTracking.Api.Models;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.EntityFramework.Models;
using TimeTracking.EntityFramework.Persistence;

namespace TimeTracking.Api.Repositories;

public class CardRepository : ICardRepository
{
    private readonly TimeTrackingDbContext _dbContext;

    public CardRepository(TimeTrackingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<EmployeeCard?> GetByUidAsync(string cardUid, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.Cards.FirstOrDefaultAsync(card => card.CardUid == cardUid, cancellationToken);
        return entity is null ? null : ToContract(entity);
    }

    public async Task<IReadOnlyList<EmployeeCard>> ListByUserAsync(long userId, CancellationToken cancellationToken) =>
        await _dbContext.Cards
            .AsNoTracking()
            .Where(card => card.UserId == userId)
            .OrderBy(card => card.CardUid)
            .Select(card => new EmployeeCard
            {
                Id = card.Id,
                UserId = card.UserId,
                CardUid = card.CardUid,
                AssignedAt = card.AssignedAt
            })
            .ToListAsync(cancellationToken);

    public async Task<EmployeeCard> UpsertAsync(long userId, string cardUid, DateTimeOffset assignedAt, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.Cards.FirstOrDefaultAsync(existing => existing.CardUid == cardUid, cancellationToken);
        if (entity is null)
        {
            entity = new EmployeeCardEntity
            {
                UserId = userId,
                CardUid = cardUid,
                AssignedAt = assignedAt
            };
            _dbContext.Cards.Add(entity);
        }
        else
        {
            entity.UserId = userId;
            entity.AssignedAt = assignedAt;
        }

        return ToContract(entity);
    }

    public async Task<EmployeeCard?> DeleteByUidAsync(string cardUid, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.Cards.FirstOrDefaultAsync(existing => existing.CardUid == cardUid, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        _dbContext.Cards.Remove(entity);
        return ToContract(entity);
    }

    public async Task<IReadOnlyList<EmployeeCard>> DeleteAllByUserAsync(long userId, CancellationToken cancellationToken)
    {
        var entities = await _dbContext.Cards.Where(card => card.UserId == userId).ToListAsync(cancellationToken);
        _dbContext.Cards.RemoveRange(entities);
        return entities.Select(ToContract).ToArray();
    }

    private static EmployeeCard ToContract(EmployeeCardEntity entity) =>
        new()
        {
            Id = entity.Id,
            UserId = entity.UserId,
            CardUid = entity.CardUid,
            AssignedAt = entity.AssignedAt
        };
}
