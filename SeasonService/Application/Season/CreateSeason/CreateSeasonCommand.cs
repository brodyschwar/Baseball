using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Season.CreateSeason;

public record CreateSeasonCommand(LeagueId LeagueId, int Year) : ICommand;
