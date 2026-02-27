using MassTransit;
using Microsoft.Extensions.Logging;

namespace ApprovalService.Infrastructure.Messaging.Publishers;

public interface IIntegrationEventPublisher
{
    Task PublishAsync<T>(T @event, CancellationToken cancellationToken = default) where T : class;
}

public class IntegrationEventPublisher : IIntegrationEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<IntegrationEventPublisher> _logger;

    public IntegrationEventPublisher(IPublishEndpoint publishEndpoint, ILogger<IntegrationEventPublisher> logger)
    {
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishAsync<T>(T @event, CancellationToken cancellationToken = default) where T : class
    {
        _logger.LogInformation("Publishing integration event: {EventType}", typeof(T).Name);
        await _publishEndpoint.Publish(@event, cancellationToken);
    }
}
