using SeasonService.Domain.Enums;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Events;

/// <summary>
/// Raised when a game slot is created. This is the key integration event — downstream
/// services (Game Data Service, Prediction Service) subscribe to it to know that a game
/// slot exists before live data arrives. The payload is self-contained so consumers do
/// not need a follow-up read on the producer.
/// </summary>
[OutboxEventType("season.game-scheduled")]
public record GameScheduled(
    ScheduledGameId ScheduledGameId,
    SeasonId SeasonId,
    TeamId HomeTeamId,
    TeamId AwayTeamId,
    StadiumId StadiumId,
    DateTimeOffset ScheduledAt,
    GameType GameType,
    DateTimeOffset OccurredAt) : IDomainEvent;
