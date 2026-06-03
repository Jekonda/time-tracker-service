using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using TimeTracking.Api.Configuration;
using TimeTracking.Api.Models;
using TimeTracking.Api.Services.Contracts;

namespace TimeTracking.Api.Services;

public class RabbitMqMessageProducer : IMessageProducer
{
    private readonly IOptions<RabbitMqOptions> _options;
    private readonly ILogger<RabbitMqMessageProducer> _logger;

    public RabbitMqMessageProducer(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqMessageProducer> logger)
    {
        _options = options;
        _logger = logger;
    }

    public Task PublishAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var rabbitOptions = _options.Value;
        if (!rabbitOptions.Enabled)
        {
            _logger.LogDebug("RabbitMQ publishing is disabled. Skipped {EventType}.", integrationEvent.EventType);
            return Task.CompletedTask;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var factory = new ConnectionFactory
        {
            HostName = rabbitOptions.HostName,
            Port = rabbitOptions.Port,
            UserName = rabbitOptions.UserName,
            Password = rabbitOptions.Password,
            VirtualHost = rabbitOptions.VirtualHost
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.ExchangeDeclare(
            exchange: rabbitOptions.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);

        var json = JsonSerializer.Serialize(
            integrationEvent,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
        var body = Encoding.UTF8.GetBytes(json);

        var properties = channel.CreateBasicProperties();
        properties.ContentType = "application/json";
        properties.DeliveryMode = 2;
        properties.Type = integrationEvent.EventType;
        properties.Timestamp = new AmqpTimestamp(integrationEvent.OccurredAt.ToUnixTimeSeconds());

        channel.BasicPublish(
            exchange: rabbitOptions.ExchangeName,
            routingKey: integrationEvent.EventType,
            basicProperties: properties,
            body: body);

        return Task.CompletedTask;
    }
}
