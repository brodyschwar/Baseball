using System.Reflection;
using Baseball.Messaging.Conventions;
using LeagueService.Domain;
using LeagueService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.League.Events;
using DomainEvent = LeagueService.Domain.Events;

namespace LeagueService.Infrastructure.Outbox;

/// <summary>
/// Registers an <see cref="IOutboxRoute"/> per League domain event. Keys are derived from
/// each domain event's <see cref="OutboxEventTypeAttribute"/> — the same attribute that
/// <c>OutboxWriter</c> stamps onto outbox rows — so there is a single source of truth for
/// the discriminator strings. The generic parameter on each <see cref="OutboxRoute{T}"/>
/// is the public contract type that will be deserialized from the payload.
/// </summary>
internal sealed class LeagueOutboxRouteRegistry : IOutboxRouteRegistry
{
    private readonly Dictionary<string, IOutboxRoute> _routes;

    public LeagueOutboxRouteRegistry()
    {
        _routes = new Dictionary<string, IOutboxRoute>
        {
            [Key<DomainEvent.LeagueRegistered>()] = new OutboxRoute<Contract.LeagueRegistered>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.LeagueRenamed>()] = new OutboxRoute<Contract.LeagueRenamed>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.LeagueStructureAdded>()] = new OutboxRoute<Contract.LeagueStructureAdded>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.LeagueStructureDeactivated>()] = new OutboxRoute<Contract.LeagueStructureDeactivated>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.ConferenceAdded>()] = new OutboxRoute<Contract.ConferenceAdded>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.ConferenceRenamed>()] = new OutboxRoute<Contract.ConferenceRenamed>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.DivisionAdded>()] = new OutboxRoute<Contract.DivisionAdded>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.DivisionRenamed>()] = new OutboxRoute<Contract.DivisionRenamed>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.LeagueExternalIdAssigned>()] = new OutboxRoute<Contract.LeagueExternalIdAssigned>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),

            [Key<DomainEvent.LeagueExternalIdRemoved>()] = new OutboxRoute<Contract.LeagueExternalIdRemoved>(
                TopicNames.Ref.Leagues,
                e => PartitionKeys.ForAggregate(e.LeagueId)),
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
