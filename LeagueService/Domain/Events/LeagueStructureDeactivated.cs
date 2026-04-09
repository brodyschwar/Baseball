using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.structure-deactivated")]
public record LeagueStructureDeactivated(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    DateOnly EffectiveTo,
    DateTimeOffset OccurredAt) : IDomainEvent;
