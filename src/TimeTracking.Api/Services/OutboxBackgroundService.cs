using System.Text.Json;
using Microsoft.Extensions.Options;
using Npgsql;
using TimeTracking.Api.Configuration;
using TimeTracking.Api.Models;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.Api.Services.Contracts;

namespace TimeTracking.Api.Services;

public class OutboxBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<OutboxDispatcherOptions> _options;
    private readonly ILogger<OutboxBackgroundService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public OutboxBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<OutboxDispatcherOptions> options,
        ILogger<OutboxBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.Value.PollIntervalSeconds));
        using var timer = new PeriodicTimer(interval);

        do
        {
            await DispatchBatchAsync(cancellationToken);
        }
        while (await timer.WaitForNextTickAsync(cancellationToken));
    }

    private async Task DispatchBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutboxMessageRepository>();
        var producer = scope.ServiceProvider.GetRequiredService<IMessageProducer>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var dispatcherOptions = _options.Value;
        IReadOnlyList<OutboxMessage> messages;

        try
        {
            messages = await outbox.GetPendingAsync(
                Math.Max(1, dispatcherOptions.BatchSize),
                Math.Max(1, dispatcherOptions.MaxRetries),
                cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == "42P01")
        {
            _logger.LogInformation(
                "Outbox table is not available yet. Skipping this dispatch cycle and waiting for migrations to finish.");
            return;
        }

        foreach (var message in messages)
        {
            try
            {
                var integrationEvent = JsonSerializer.Deserialize<IntegrationEvent>(message.Payload, JsonOptions)
                    ?? throw new InvalidOperationException($"Outbox message '{message.Id}' payload is empty.");

                await producer.PublishAsync(integrationEvent, cancellationToken);
                await outbox.MarkProcessedAsync(message.Id, DateTimeOffset.UtcNow, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Failed to publish outbox message {OutboxMessageId}.", message.Id);
                await outbox.MarkFailedAsync(message.Id, exception.Message, DateTimeOffset.UtcNow, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
        }
    }
}
