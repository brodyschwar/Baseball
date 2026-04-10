using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.ScheduledGame.RescheduleGame;

public record RescheduleGameCommand(
    ScheduledGameId   GameId,
    DateTimeOffset    NewScheduledAt) : ICommand;
