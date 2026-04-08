using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.AddPlayerAlias;

public record AddPlayerAliasCommand(
    PlayerId PlayerId,
    string Value,
    string? Source) : ICommand<PlayerAliasId>;
