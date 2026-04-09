using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Events;

[OutboxEventType("season.team-removed")]
public record TeamRemovedFromSeason(
    SeasonId SeasonId,
    TeamId TeamId,
    DateTimeOffset OccurredAt) : IDomainEvent;
