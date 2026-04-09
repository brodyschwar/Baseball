using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.division-added")]
public record DivisionAdded(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    ConferenceId ConferenceId,
    DivisionId DivisionId,
    string DivisionName,
    DateTimeOffset OccurredAt) : IDomainEvent;
