using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Commands.Player.UpdatePlayerCoreAttributes;

public record UpdatePlayerCoreAttributesCommand(
    PlayerId PlayerId,
    FullName? Name,
    BirthCity? BirthCity,
    int? HeightInches,
    DateOnly? DebutDate) : ICommand;
