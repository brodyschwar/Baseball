using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.RemovePlayerAlias;

public record RemovePlayerAliasCommand(
    PlayerId PlayerId,
    PlayerAliasId AliasId) : ICommand;
