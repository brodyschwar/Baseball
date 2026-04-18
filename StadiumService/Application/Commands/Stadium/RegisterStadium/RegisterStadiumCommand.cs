using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Commands.Stadium.RegisterStadium;

public record RegisterStadiumCommand(
    string Name,
    Location Location,
    DateOnly OpenedOn,
    RoofType RoofType,
    StadiumOrientation Orientation,
    PlayingSurfaceType PlayingSurface,
    int Elevation,
    int? Capacity,
    FieldDimensions? Dimensions,
    IReadOnlyList<StadiumExternalId> InitialExternalIds) : ICommand<StadiumId>;
