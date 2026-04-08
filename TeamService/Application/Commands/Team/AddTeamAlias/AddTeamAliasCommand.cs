using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Commands.Team.AddTeamAlias;

public record AddTeamAliasCommand(
    TeamId TeamId,
    string Value,
    string? Source) : ICommand<TeamAliasId>;
