using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Events;

[OutboxEventType("season.team-added")]
public record TeamAddedToSeason(
    SeasonId SeasonId,
    TeamId TeamId,
    DivisionId DivisionId,
    ConferenceId ConferenceId,
    DateTimeOffset OccurredAt) : IDomainEvent;
