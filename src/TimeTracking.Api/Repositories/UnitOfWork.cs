using Microsoft.EntityFrameworkCore.Storage;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.EntityFramework.Persistence;

namespace TimeTracking.Api.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly TimeTrackingDbContext _dbContext;

    public UnitOfWork(TimeTrackingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        var currentTransaction = _dbContext.Database.CurrentTransaction;
        if (currentTransaction is not null)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
