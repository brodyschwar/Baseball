using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.Enums;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.AssignLeagueExternalId;

public record AssignLeagueExternalIdCommand(
    LeagueId LeagueId,
    LeagueExternalIdSource Source,
    string Value) : ICommand;
