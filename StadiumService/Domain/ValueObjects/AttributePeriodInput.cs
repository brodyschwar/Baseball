using StadiumService.Domain.Enums;

namespace StadiumService.Domain.ValueObjects;

/// <summary>
/// Input for seeding one attribute period at stadium registration.
/// Not a persisted entity — used only as input to <see cref="Stadium.Stadium.Register"/>.
/// </summary>
public record AttributePeriodInput(
    DateOnly EffectiveFrom,
    PlayingSurfaceType PlayingSurface,
    RoofType RoofType,
    int? Capacity,
    FieldDimensions? Dimensions);
