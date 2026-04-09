using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Commands.Stadium.UpdateStadiumAttributes;

/// <summary>
/// Updates any combination of the mutable stadium attributes.
/// Pass null for Name/PlayingSurface/Capacity/Dimensions to leave unchanged.
/// Set ClearCapacity=true or ClearDimensions=true to explicitly null those values.
/// </summary>
public record UpdateStadiumAttributesCommand(
    StadiumId StadiumId,
    string? Name,
    PlayingSurfaceType? PlayingSurface,
    bool ClearCapacity,
    int? Capacity,
    bool ClearDimensions,
    FieldDimensions? Dimensions) : ICommand;
