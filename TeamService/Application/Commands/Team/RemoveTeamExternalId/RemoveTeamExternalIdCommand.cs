using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Commands.Team.RemoveTeamExternalId;

public record RemoveTeamExternalIdCommand(
    TeamId TeamId,
    TeamExternalIdSource Source) : ICommand;
