using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.InsertPlayerStatusPeriod;

public record InsertPlayerStatusPeriodCommand(
    PlayerId PlayerId,
    PlayerStatus Status,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo) : ICommand;
