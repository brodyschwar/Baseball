using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Season.AddTeamToSeason;

public record AddTeamToSeasonCommand(
    LeagueId  LeagueId,
    int       Year,
    TeamId    TeamId,
    DivisionId DivisionId) : ICommand;
