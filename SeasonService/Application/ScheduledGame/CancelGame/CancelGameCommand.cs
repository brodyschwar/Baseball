using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.ScheduledGame.CancelGame;

public record CancelGameCommand(ScheduledGameId GameId) : ICommand;
