using System.Reflection;
using Baseball.Messaging.Conventions;
using SeasonService.Domain;
using SeasonService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.Season.Events;
using DomainEvent = SeasonService.Domain.Events;

namespace SeasonService.Infrastructure.Outbox;

/// <summary>
/// Registers an <see cref="IOutboxRoute"/> per Season domain event. Keys are derived from
/// each domain event's <see cref="OutboxEventTypeAttribute"/> — the same attribute that
/// <c>OutboxWriter</c> stamps onto outbox rows — so there is a single source of truth for
/// the discriminator strings.
///
/// All events route to <see cref="TopicNames.Ref.Seasons"/> and are partitioned by
/// SeasonId serialized as <c>"{league_id}:{year}"</c> for locality across season-related
/// downstream consumers.
/// </summary>
internal sealed class SeasonOutboxRouteRegistry : IOutboxRouteRegistry
{
    private readonly Dictionary<string, IOutboxRoute> _routes;

    public SeasonOutboxRouteRegistry()
    {
        _routes = new Dictionary<string, IOutboxRoute>
        {
            [Key<DomainEvent.SeasonCreated>()] = new OutboxRoute<Contract.SeasonCreated>(
                TopicNames.Ref.Seasons,
                e => SeasonKey(e.LeagueId, e.Year)),

            [Key<DomainEvent.TeamAddedToSeason>()] = new OutboxRoute<Contract.TeamAddedToSeason>(
                TopicNames.Ref.Seasons,
                e => SeasonKey(e.LeagueId, e.Year)),

            [Key<DomainEvent.TeamRemovedFromSeason>()] = new OutboxRoute<Contract.TeamRemovedFromSeason>(
                TopicNames.Ref.Seasons,
                e => SeasonKey(e.LeagueId, e.Year)),

            [Key<DomainEvent.GameScheduled>()] = new OutboxRoute<Contract.GameScheduled>(
                TopicNames.Ref.Seasons,
                e => SeasonKey(e.LeagueId, e.Year)),

            [Key<DomainEvent.GameRescheduled>()] = new OutboxRoute<Contract.GameRescheduled>(
                TopicNames.Ref.Seasons,
                e => SeasonKey(e.LeagueId, e.Year)),

            [Key<DomainEvent.GameCancelled>()] = new OutboxRoute<Contract.GameCancelled>(
                TopicNames.Ref.Seasons,
                e => SeasonKey(e.LeagueId, e.Year)),

            [Key<DomainEvent.GamePostponed>()] = new OutboxRoute<Contract.GamePostponed>(
                TopicNames.Ref.Seasons,
                e => SeasonKey(e.LeagueId, e.Year)),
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

    /// <summary>
    /// Encodes a SeasonId as the canonical Kafka partition key: <c>"{leagueId}:{year}"</c>.
    /// All season-scoped events for the same season land on the same partition so
    /// downstream consumers can process them in order.
    /// </summary>
    private static string SeasonKey(Guid leagueId, int year) =>
        $"{leagueId:N}:{year}";
}
