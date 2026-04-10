using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.ScheduledGame.PostponeGame;

public record PostponeGameCommand(ScheduledGameId GameId) : ICommand;
