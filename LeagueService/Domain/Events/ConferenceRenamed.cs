using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.conference-renamed")]
public record ConferenceRenamed(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    ConferenceId ConferenceId,
    string OldName,
    string NewName,
    DateTimeOffset OccurredAt) : IDomainEvent;
