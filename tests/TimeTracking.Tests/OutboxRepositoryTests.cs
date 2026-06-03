using Microsoft.EntityFrameworkCore;
using TimeTracking.Api.Repositories;
using TimeTracking.EntityFramework.Models;
using TimeTracking.EntityFramework.Persistence;

namespace TimeTracking.Tests;

public class OutboxRepositoryTests
{
    [Fact]
    public async Task GetPendingAsync_returns_unprocessed_messages_under_retry_limit()
    {
        await using var dbContext = CreateDbContext();
        var processed = Pending(4, retryCount: 0, createdAt: new DateTimeOffset(2026, 6, 1, 13, 0, 0, TimeSpan.Zero));
        processed.ProcessedAt = new DateTimeOffset(2026, 6, 1, 13, 1, 0, TimeSpan.Zero);
        dbContext.OutboxMessages.AddRange(
            Pending(1, retryCount: 0, createdAt: new DateTimeOffset(2026, 6, 1, 10, 0, 0, TimeSpan.Zero)),
            Pending(2, retryCount: 3, createdAt: new DateTimeOffset(2026, 6, 1, 11, 0, 0, TimeSpan.Zero)),
            Pending(3, retryCount: 10, createdAt: new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero)),
            processed);
        await dbContext.SaveChangesAsync();

        var repository = new OutboxMessageRepository(dbContext);
        var pending = await repository.GetPendingAsync(batchSize: 10, maxRetries: 10, CancellationToken.None);

        Assert.Equal([1, 2], pending.Select(message => message.Id).ToArray());
    }

    [Fact]
    public async Task MarkProcessedAsync_sets_processed_and_clears_error_state()
    {
        await using var dbContext = CreateDbContext();
        var failed = Pending(1, retryCount: 1, createdAt: DateTimeOffset.UtcNow);
        failed.FailedAt = DateTimeOffset.UtcNow;
        failed.LastError = "boom";
        dbContext.OutboxMessages.Add(failed);
        await dbContext.SaveChangesAsync();

        var processedAt = new DateTimeOffset(2026, 6, 1, 14, 0, 0, TimeSpan.Zero);
        var repository = new OutboxMessageRepository(dbContext);
        await repository.MarkProcessedAsync(1, processedAt, CancellationToken.None);
        await dbContext.SaveChangesAsync();

        var message = await dbContext.OutboxMessages.SingleAsync(message => message.Id == 1);
        Assert.Equal(processedAt, message.ProcessedAt);
        Assert.Null(message.FailedAt);
        Assert.Null(message.LastError);
    }

    [Fact]
    public async Task MarkFailedAsync_records_error_and_increments_retry_count()
    {
        await using var dbContext = CreateDbContext();
        dbContext.OutboxMessages.Add(Pending(1, retryCount: 1, createdAt: DateTimeOffset.UtcNow));
        await dbContext.SaveChangesAsync();

        var failedAt = new DateTimeOffset(2026, 6, 1, 14, 0, 0, TimeSpan.Zero);
        var repository = new OutboxMessageRepository(dbContext);
        await repository.MarkFailedAsync(1, "rabbit unavailable", failedAt, CancellationToken.None);
        await dbContext.SaveChangesAsync();

        var message = await dbContext.OutboxMessages.SingleAsync(message => message.Id == 1);
        Assert.Equal(2, message.RetryCount);
        Assert.Equal(failedAt, message.FailedAt);
        Assert.Equal("rabbit unavailable", message.LastError);
    }

    private static TimeTrackingDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TimeTrackingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TimeTrackingDbContext(options);
    }

    private static OutboxMessageEntity Pending(long id, int retryCount, DateTimeOffset createdAt) =>
        new()
        {
            Id = id,
            EventType = "card.assigned",
            RoutingKey = "card.assigned",
            Payload = "{}",
            OccurredAt = createdAt,
            CreatedAt = createdAt,
            RetryCount = retryCount
        };
}
