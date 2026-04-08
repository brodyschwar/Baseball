using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Commands.Team.AssignTeamExternalId;

public record AssignTeamExternalIdCommand(
    TeamId TeamId,
    TeamExternalId ExternalId) : ICommand;
