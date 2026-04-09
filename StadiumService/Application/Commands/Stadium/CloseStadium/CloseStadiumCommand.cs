using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Commands.Stadium.CloseStadium;

public record CloseStadiumCommand(
    StadiumId StadiumId,
    DateOnly ClosedOn) : ICommand;
