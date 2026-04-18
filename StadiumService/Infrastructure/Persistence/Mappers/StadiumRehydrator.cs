using ErrorOr;
using StadiumService.Domain;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumService.Domain.Stadium;
using StadiumService.Infrastructure.Abstractions.Mapping;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Reconstructs the <see cref="DomainStadium"/> aggregate from its persisted form
/// via <see cref="DomainStadium.Rehydrate"/>. Does not raise any domain events.
/// </summary>
public sealed class StadiumRehydrator : IRehydrator<StadiumPersistenceModel, DomainStadium>
{
    public ErrorOr<DomainStadium> Rehydrate(StadiumPersistenceModel model)
    {
        var location = model.LocationState is not null
            ? Location.WithState(model.LocationCity, model.LocationState, model.LocationCountry)
            : Location.WithoutState(model.LocationCity, model.LocationCountry);

        var attributePeriods = model.AttributePeriods
            .OrderBy(p => p.EffectiveFrom)
            .Select(p => new StadiumAttributesPeriod(
                StadiumAttributesPeriodId.From(p.Id),
                (PlayingSurfaceType)p.PlayingSurface,
                (RoofType)p.RoofType,
                p.Capacity,
                BuildDimensions(p),
                p.EffectiveFrom,
                p.EffectiveTo))
            .ToList();

        var externalIds = model.ExternalIds
            .Select(e => new StadiumExternalId((StadiumExternalIdSource)e.Source, e.Value))
            .ToList();

        return DomainStadium.Rehydrate(
            id:               StadiumId.FromGuid(model.Id),
            name:             model.Name,
            location:         location,
            openedOn:         model.OpenedOn,
            closedOn:         model.ClosedOn,
            orientation:      (StadiumOrientation)model.Orientation,
            elevation:        model.Elevation,
            attributePeriods: attributePeriods,
            externalIds:      externalIds);
    }

    private static FieldDimensions? BuildDimensions(StadiumAttributesPeriodPersistenceModel p)
    {
        var lf = p.DimensionsLeftField;
        var c  = p.DimensionsCenter;
        var rf = p.DimensionsRightField;

        // All three required columns null → no dimensions recorded (valid state).
        if (lf is null && c is null && rf is null)
            return null;

        // Any one of the three required columns null while others are non-null is a
        // data integrity error — fail loudly rather than silently constructing a partial value.
        if (lf is null || c is null || rf is null)
            throw new DomainException(
                $"Stadium attribute period {p.Id}: dimensions data is corrupt — " +
                "dimensions_left_field, dimensions_center, and dimensions_right_field must all " +
                $"be non-null or all null. Got: left_field={lf}, center={c}, right_field={rf}.");

        return new FieldDimensions(
            lf.Value,
            c.Value,
            rf.Value,
            p.DimensionsLeftCenter,
            p.DimensionsRightCenter);
    }
}
