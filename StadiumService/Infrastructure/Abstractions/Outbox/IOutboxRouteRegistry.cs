namespace StadiumService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Lookup from an outbox event-type discriminator to the route that knows how to
/// deserialize and publish it.
/// </summary>
public interface IOutboxRouteRegistry
{
    bool TryGetRoute(string eventType, out IOutboxRoute route);
}
