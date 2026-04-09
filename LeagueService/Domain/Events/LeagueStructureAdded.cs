using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.structure-added")]
public record LeagueStructureAdded(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    DateOnly EffectiveFrom,
    DateTimeOffset OccurredAt) : IDomainEvent;
