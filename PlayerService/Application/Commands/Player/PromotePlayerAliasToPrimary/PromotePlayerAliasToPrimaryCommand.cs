using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.PromotePlayerAliasToPrimary;

public record PromotePlayerAliasToPrimaryCommand(
    PlayerId PlayerId,
    PlayerAliasId AliasId) : ICommand;
