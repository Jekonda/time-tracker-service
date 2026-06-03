using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TimeTracking.Api.Models;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.EntityFramework.Models;
using TimeTracking.EntityFramework.Persistence;

namespace TimeTracking.Api.Repositories;

public class OutboxMessageRepository : IOutboxMessageRepository
{
    private readonly TimeTrackingDbContext _dbContext;

    public OutboxMessageRepository(TimeTrackingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, int maxRetries, CancellationToken cancellationToken) =>
        await _dbContext.OutboxMessages
            .AsNoTracking()
            .Where(message => message.ProcessedAt == null && message.RetryCount < maxRetries)
            .OrderBy(message => message.CreatedAt)
            .Take(batchSize)
            .Select(message => new OutboxMessage
            {
                Id = message.Id,
                EventType = message.EventType,
                RoutingKey = message.RoutingKey,
                Payload = message.Payload,
                OccurredAt = message.OccurredAt,
                CreatedAt = message.CreatedAt,
                ProcessedAt = message.ProcessedAt,
                FailedAt = message.FailedAt,
                RetryCount = message.RetryCount,
                LastError = message.LastError
            })
            .ToListAsync(cancellationToken);

    public async Task MarkProcessedAsync(long id, DateTimeOffset processedAt, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.OutboxMessages.FirstAsync(message => message.Id == id, cancellationToken);
        entity.ProcessedAt = processedAt;
        entity.FailedAt = null;
        entity.LastError = null;
    }

    public async Task MarkFailedAsync(long id, string error, DateTimeOffset failedAt, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.OutboxMessages.FirstAsync(message => message.Id == id, cancellationToken);
        entity.FailedAt = failedAt;
        entity.LastError = error;
        entity.RetryCount++;
    }
    
    public async Task AddAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var json = JsonSerializer.Serialize(
            integrationEvent,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });

        await _dbContext.OutboxMessages.AddAsync(
            new OutboxMessageEntity
            {
                EventType = integrationEvent.EventType,
                RoutingKey = integrationEvent.EventType,
                Payload = json,
                OccurredAt = integrationEvent.OccurredAt,
                CreatedAt = DateTimeOffset.UtcNow
            });
    }

}
