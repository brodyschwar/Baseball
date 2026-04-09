using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Events;

[OutboxEventType("season.created")]
public record SeasonCreated(
    SeasonId SeasonId,
    LeagueId LeagueId,
    int Year,
    DateTimeOffset OccurredAt) : IDomainEvent;
