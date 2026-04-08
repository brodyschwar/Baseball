using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.RegisterPlayer;

public record RegisterPlayerCommand(
    FullName Name,
    DateOnly DateOfBirth,
    BirthCity BirthCity,
    BattingHandedness BattingHandedness,
    ThrowingHandedness ThrowingHandedness,
    int? HeightInches,
    DateOnly? DebutDate,
    IReadOnlyList<PlayerExternalId> InitialExternalIds) : ICommand<PlayerId>;
