using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.AssignPlayerExternalId;

public record AssignPlayerExternalIdCommand(
    PlayerId PlayerId,
    PlayerExternalId ExternalId) : ICommand;
