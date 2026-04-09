using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.division-renamed")]
public record DivisionRenamed(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    ConferenceId ConferenceId,
    DivisionId DivisionId,
    string OldName,
    string NewName,
    DateTimeOffset OccurredAt) : IDomainEvent;
