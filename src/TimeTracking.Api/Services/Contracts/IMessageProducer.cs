using TimeTracking.Api.Models;

namespace TimeTracking.Api.Services.Contracts;

public interface IMessageProducer
{
    Task PublishAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken);
}
