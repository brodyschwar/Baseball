using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Events;

[OutboxEventType("season.game-postponed")]
public record GamePostponed(
    ScheduledGameId ScheduledGameId,
    SeasonId SeasonId,
    DateTimeOffset OriginalScheduledAt,
    DateTimeOffset OccurredAt) : IDomainEvent;
