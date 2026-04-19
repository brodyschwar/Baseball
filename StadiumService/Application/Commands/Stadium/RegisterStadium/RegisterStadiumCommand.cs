using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Commands.Stadium.RegisterStadium;

public record RegisterStadiumCommand(
    string Name,
    Location Location,
    DateOnly OpenedOn,
    StadiumOrientation Orientation,
    int Elevation,
    IReadOnlyList<AttributePeriodInput> AttributePeriods,
    IReadOnlyList<StadiumExternalId> InitialExternalIds) : ICommand<StadiumId>;
