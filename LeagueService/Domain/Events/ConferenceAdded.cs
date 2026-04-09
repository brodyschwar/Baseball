using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.conference-added")]
public record ConferenceAdded(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    ConferenceId ConferenceId,
    string ConferenceName,
    DateTimeOffset OccurredAt) : IDomainEvent;
