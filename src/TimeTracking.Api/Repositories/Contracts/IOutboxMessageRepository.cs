using TimeTracking.Api.Models;

namespace TimeTracking.Api.Repositories.Contracts;

public interface IOutboxMessageRepository
{
    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, int maxRetries, CancellationToken cancellationToken);
    
    Task MarkProcessedAsync(long id, DateTimeOffset processedAt, CancellationToken cancellationToken);
    
    Task MarkFailedAsync(long id, string error, DateTimeOffset failedAt, CancellationToken cancellationToken);

    Task AddAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken);
}
