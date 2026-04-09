using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.registered")]
public record LeagueRegistered(
    LeagueId LeagueId,
    string Name,
    string Abbreviation,
    DateTimeOffset OccurredAt) : IDomainEvent;
