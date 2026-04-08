using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.ChangePlayerStatus;

public record ChangePlayerStatusCommand(
    PlayerId PlayerId,
    PlayerStatus NewStatus,
    DateOnly EffectiveFrom) : ICommand;
