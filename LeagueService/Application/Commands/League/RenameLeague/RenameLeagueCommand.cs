using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.RenameLeague;

public record RenameLeagueCommand(LeagueId LeagueId, string NewName) : ICommand;
