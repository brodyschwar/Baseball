using System.Reflection;
using Baseball.Messaging.Conventions;
using StadiumService.Domain;
using StadiumService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.Stadium.Events;
using DomainEvent = StadiumService.Domain.Events;

namespace StadiumService.Infrastructure.Outbox;

/// <summary>
/// Registers an <see cref="IOutboxRoute"/> per Stadium domain event. Keys are derived from
/// each domain event's <see cref="OutboxEventTypeAttribute"/> — the same attribute that
/// <c>OutboxWriter</c> stamps onto outbox rows — so there is a single source of truth for
/// the discriminator strings. The generic parameter on each <see cref="OutboxRoute{T}"/>
/// is the public contract type that will be deserialized from the payload.
/// </summary>
internal sealed class StadiumOutboxRouteRegistry : IOutboxRouteRegistry
{
    private readonly Dictionary<string, IOutboxRoute> _routes;

    public StadiumOutboxRouteRegistry()
    {
        _routes = new Dictionary<string, IOutboxRoute>
        {
            [Key<DomainEvent.StadiumRegistered>()] = new OutboxRoute<Contract.StadiumRegistered>(
                TopicNames.Ref.Stadiums,
                e => PartitionKeys.ForAggregate(e.StadiumId)),

            [Key<DomainEvent.StadiumAttributesUpdated>()] = new OutboxRoute<Contract.StadiumAttributesUpdated>(
                TopicNames.Ref.Stadiums,
                e => PartitionKeys.ForAggregate(e.StadiumId)),

            [Key<DomainEvent.StadiumAttributesPeriodOpened>()] = new OutboxRoute<Contract.StadiumAttributesPeriodOpened>(
                TopicNames.Ref.Stadiums,
                e => PartitionKeys.ForAggregate(e.StadiumId)),

            [Key<DomainEvent.StadiumClosed>()] = new OutboxRoute<Contract.StadiumClosed>(
                TopicNames.Ref.Stadiums,
                e => PartitionKeys.ForAggregate(e.StadiumId)),

            [Key<DomainEvent.StadiumExternalIdAssigned>()] = new OutboxRoute<Contract.StadiumExternalIdAssigned>(
                TopicNames.Ref.Stadiums,
                e => PartitionKeys.ForAggregate(e.StadiumId)),

            [Key<DomainEvent.StadiumExternalIdRemoved>()] = new OutboxRoute<Contract.StadiumExternalIdRemoved>(
                TopicNames.Ref.Stadiums,
                e => PartitionKeys.ForAggregate(e.StadiumId)),
        };
    }

    public bool TryGetRoute(string eventType, out IOutboxRoute route) =>
        _routes.TryGetValue(eventType, out route!);

    /// <summary>
    /// Reads the <see cref="OutboxEventTypeAttribute"/> discriminator from <typeparamref name="T"/>.
    /// Fails fast at startup if a domain event class is missing the attribute.
    /// </summary>
    private static string Key<T>() =>
        typeof(T).GetCustomAttribute<OutboxEventTypeAttribute>()?.Value
        ?? throw new InvalidOperationException(
            $"'{typeof(T).Name}' is missing [OutboxEventType(...)]. " +
            "All domain events registered in the route registry must declare a stable discriminator.");
}
