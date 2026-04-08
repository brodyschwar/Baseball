using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Commands.Team.RemoveTeamAlias;

public record RemoveTeamAliasCommand(
    TeamId TeamId,
    TeamAliasId AliasId) : ICommand;
