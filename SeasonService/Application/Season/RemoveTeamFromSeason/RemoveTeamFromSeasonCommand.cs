using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Season.RemoveTeamFromSeason;

public record RemoveTeamFromSeasonCommand(LeagueId LeagueId, int Year, TeamId TeamId) : ICommand;
