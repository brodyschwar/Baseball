using System.Reflection;
using Baseball.Messaging.Conventions;
using PlayerService.Domain;
using PlayerService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.Player.Events;
using DomainEvent = PlayerService.Domain.Events;

namespace PlayerService.Infrastructure.Outbox;

/// <summary>
/// Registers an <see cref="IOutboxRoute"/> per Player domain event. Keys are derived from
/// each domain event's <see cref="OutboxEventTypeAttribute"/> — the same attribute that
/// <c>OutboxWriter</c> stamps onto outbox rows — so there is a single source of truth for
/// the discriminator strings. The generic parameter on each <see cref="OutboxRoute{T}"/>
/// is the public contract type that will be deserialized from the payload.
/// </summary>
internal sealed class PlayerOutboxRouteRegistry : IOutboxRouteRegistry
{
    private readonly Dictionary<string, IOutboxRoute> _routes;

    public PlayerOutboxRouteRegistry()
    {
        _routes = new Dictionary<string, IOutboxRoute>
        {
            [Key<DomainEvent.PlayerRegistered>()] = new OutboxRoute<Contract.PlayerRegistered>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerCoreAttributesUpdated>()] = new OutboxRoute<Contract.PlayerCoreAttributesUpdated>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerExternalIdAssigned>()] = new OutboxRoute<Contract.PlayerExternalIdAssigned>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerExternalIdRemoved>()] = new OutboxRoute<Contract.PlayerExternalIdRemoved>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerAliasAdded>()] = new OutboxRoute<Contract.PlayerAliasAdded>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerAliasRemoved>()] = new OutboxRoute<Contract.PlayerAliasRemoved>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerAliasPromoted>()] = new OutboxRoute<Contract.PlayerAliasPromoted>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerStatusChanged>()] = new OutboxRoute<Contract.PlayerStatusChanged>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerStatusPeriodInserted>()] = new OutboxRoute<Contract.PlayerStatusPeriodInserted>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId)),

            [Key<DomainEvent.PlayerStatusPeriodRemoved>()] = new OutboxRoute<Contract.PlayerStatusPeriodRemoved>(
                TopicNames.Ref.Players,
                e => PartitionKeys.ForAggregate(e.PlayerId))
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
