using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.RegisterLeague;

public record RegisterLeagueCommand(string Name, string Abbreviation) : ICommand<LeagueId>;
