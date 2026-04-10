using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.Enums;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.ScheduledGame.ScheduleGame;

public record ScheduleGameCommand(
    LeagueId      LeagueId,
    int           Year,
    TeamId        HomeTeamId,
    TeamId        AwayTeamId,
    StadiumId     StadiumId,
    DateTimeOffset ScheduledAt,
    GameType      GameType) : ICommand<ScheduledGameId>;
