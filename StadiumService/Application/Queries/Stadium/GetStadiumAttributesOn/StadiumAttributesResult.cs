using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Queries.Stadium.GetStadiumAttributesOn;

/// <summary>
/// Projection result returned by <see cref="GetStadiumAttributesOnQuery"/>.
/// Excludes identity/lifecycle fields (StadiumId, OpenedOn, ClosedOn) and external IDs.
/// The Presentation layer maps this to the proto <c>StadiumAttributes</c> message.
/// </summary>
public record StadiumAttributesResult(
    string Name,
    Location Location,
    StadiumType Type,
    StadiumOrientation Orientation,
    PlayingSurfaceType PlayingSurface,
    int Elevation,
    int? Capacity,
    FieldDimensions? Dimensions);
