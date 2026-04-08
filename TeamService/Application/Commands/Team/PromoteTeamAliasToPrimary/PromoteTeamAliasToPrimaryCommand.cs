using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Commands.Team.PromoteTeamAliasToPrimary;

public record PromoteTeamAliasToPrimaryCommand(
    TeamId TeamId,
    TeamAliasId AliasId) : ICommand;
