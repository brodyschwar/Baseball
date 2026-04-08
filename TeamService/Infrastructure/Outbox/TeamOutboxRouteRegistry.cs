using System.Reflection;
using Baseball.Messaging.Conventions;
using TeamService.Domain;
using TeamService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.Team.Events;
using DomainEvent = TeamService.Domain.Events;

namespace TeamService.Infrastructure.Outbox;

/// <summary>
/// Registers an <see cref="IOutboxRoute"/> per Team domain event. Keys are derived from
/// each domain event's <see cref="OutboxEventTypeAttribute"/> — the same attribute that
/// <c>OutboxWriter</c> stamps onto outbox rows — so there is a single source of truth for
/// the discriminator strings.
/// </summary>
internal sealed class TeamOutboxRouteRegistry : IOutboxRouteRegistry
{
    private readonly Dictionary<string, IOutboxRoute> _routes;

    public TeamOutboxRouteRegistry()
    {
        _routes = new Dictionary<string, IOutboxRoute>
        {
            [Key<DomainEvent.TeamRegistered>()] = new OutboxRoute<Contract.TeamRegistered>(
                TopicNames.Ref.Teams,
                e => PartitionKeys.ForAggregate(e.TeamId)),

            [Key<DomainEvent.TeamIdentityChanged>()] = new OutboxRoute<Contract.TeamIdentityChanged>(
                TopicNames.Ref.Teams,
                e => PartitionKeys.ForAggregate(e.TeamId)),

            [Key<DomainEvent.TeamExternalIdAssigned>()] = new OutboxRoute<Contract.TeamExternalIdAssigned>(
                TopicNames.Ref.Teams,
                e => PartitionKeys.ForAggregate(e.TeamId)),

            [Key<DomainEvent.TeamExternalIdRemoved>()] = new OutboxRoute<Contract.TeamExternalIdRemoved>(
                TopicNames.Ref.Teams,
                e => PartitionKeys.ForAggregate(e.TeamId)),

            [Key<DomainEvent.TeamAliasAdded>()] = new OutboxRoute<Contract.TeamAliasAdded>(
                TopicNames.Ref.Teams,
                e => PartitionKeys.ForAggregate(e.TeamId)),

            [Key<DomainEvent.TeamAliasRemoved>()] = new OutboxRoute<Contract.TeamAliasRemoved>(
                TopicNames.Ref.Teams,
                e => PartitionKeys.ForAggregate(e.TeamId)),

            [Key<DomainEvent.TeamAliasPromoted>()] = new OutboxRoute<Contract.TeamAliasPromoted>(
                TopicNames.Ref.Teams,
                e => PartitionKeys.ForAggregate(e.TeamId))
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
