using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Events;

[OutboxEventType("season.game-cancelled")]
public record GameCancelled(
    ScheduledGameId ScheduledGameId,
    SeasonId SeasonId,
    DateTimeOffset OccurredAt) : IDomainEvent;
