using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Queries.Stadium.GetStadiumAttributePeriods;

/// <summary>
/// Projection result for a single <see cref="Domain.Stadium.StadiumAttributesPeriod"/>.
/// Returned by <see cref="GetStadiumAttributePeriodsQuery"/> ordered by EffectiveFrom ascending.
/// </summary>
public record StadiumAttributePeriodResult(
    Guid               PeriodId,
    DateOnly           EffectiveFrom,
    DateOnly?          EffectiveTo,
    PlayingSurfaceType PlayingSurface,
    RoofType           RoofType,
    int?               Capacity,
    FieldDimensions?   Dimensions);
