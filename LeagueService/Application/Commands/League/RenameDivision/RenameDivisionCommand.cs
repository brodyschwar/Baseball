using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.RenameDivision;

public record RenameDivisionCommand(LeagueId LeagueId, DivisionId DivisionId, string NewName) : ICommand;
