using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.RemovePlayerStatusPeriod;

public record RemovePlayerStatusPeriodCommand(
    PlayerId PlayerId,
    PlayerStatusPeriodId PeriodId) : ICommand;
