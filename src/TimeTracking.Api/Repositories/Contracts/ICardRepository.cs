using TimeTracking.Api.Models;

namespace TimeTracking.Api.Repositories.Contracts;

public interface ICardRepository
{
    Task<EmployeeCard?> GetByUidAsync(string cardUid, CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeCard>> ListByUserAsync(long userId, CancellationToken cancellationToken);
    Task<EmployeeCard> UpsertAsync(long userId, string cardUid, DateTimeOffset assignedAt, CancellationToken cancellationToken);
    Task<EmployeeCard?> DeleteByUidAsync(string cardUid, CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeCard>> DeleteAllByUserAsync(long userId, CancellationToken cancellationToken);
}
