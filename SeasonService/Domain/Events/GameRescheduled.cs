using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Events;

[OutboxEventType("season.game-rescheduled")]
public record GameRescheduled(
    ScheduledGameId ScheduledGameId,
    SeasonId SeasonId,
    DateTimeOffset PreviousScheduledAt,
    DateTimeOffset NewScheduledAt,
    DateTimeOffset OccurredAt) : IDomainEvent;
