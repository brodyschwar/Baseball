using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Events;

/// <summary>
/// Raised when a stadium is registered. Carries the full initial snapshot so the
/// integration event published downstream can stand alone without a follow-up read.
/// The initial attribute values (surface, roof type, capacity, dimensions) represent
/// the first <see cref="Stadium.StadiumAttributesPeriod"/>, effective from <see cref="OpenedOn"/>.
/// </summary>
[OutboxEventType("stadium.registered")]
public record StadiumRegistered(
    StadiumId StadiumId,
    string Name,
    Location Location,
    DateOnly OpenedOn,
    RoofType RoofType,
    StadiumOrientation Orientation,
    PlayingSurfaceType PlayingSurface,
    int Elevation,
    int? Capacity,
    FieldDimensions? Dimensions,
    IReadOnlyList<StadiumExternalId> InitialExternalIds,
    DateTimeOffset OccurredAt) : IDomainEvent;
