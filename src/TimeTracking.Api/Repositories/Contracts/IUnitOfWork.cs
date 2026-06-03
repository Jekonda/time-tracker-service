namespace TimeTracking.Api.Repositories.Contracts;

public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken cancellationToken);
}
