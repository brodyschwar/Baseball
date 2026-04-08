using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.RemovePlayerExternalId;

public record RemovePlayerExternalIdCommand(
    PlayerId PlayerId,
    PlayerExternalIdSource Source) : ICommand;
