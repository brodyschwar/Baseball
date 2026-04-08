using Baseball.Messaging.Producer;
using ErrorOr;
using PlayerService.Infrastructure.Abstractions.Outbox;

namespace PlayerService.Infrastructure.Outbox;

/// <summary>
/// Looks up the route for a message's event type and delegates to
/// <see cref="IOutboxRoute.PublishAsync"/> via the Kafka <see cref="IEventPublisher"/>.
/// </summary>
internal sealed class OutboxMessageDispatcher(
    IOutboxRouteRegistry _routeRegistry,
    IEventPublisher _publisher) : IOutboxMessageDispatcher
{
    public async Task<ErrorOr<Success>> DispatchAsync(OutboxMessage message, CancellationToken ct = default)
    {
        if (!_routeRegistry.TryGetRoute(message.EventType, out var route))
            return Error.Failure(
                "OutboxMessageDispatcher.DispatchAsync",
                $"No route found for event type {message.EventType}");

        return await route.PublishAsync(message, _publisher, ct);
    }
}
