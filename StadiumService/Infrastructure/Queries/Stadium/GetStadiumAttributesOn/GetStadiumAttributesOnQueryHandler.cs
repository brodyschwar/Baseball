using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Queries.Stadium.GetStadiumAttributesOn;
using StadiumService.Application.Stadium;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Abstractions;

namespace StadiumService.Infrastructure.Queries.Stadium.GetStadiumAttributesOn;

/// <summary>
/// Projection query: checks active-on-date first, then finds the attribute period
/// that was effective on that date. Returns NOT_FOUND if the stadium does not exist,
/// was not active on the given date, or has no attribute period covering that date.
/// </summary>
public class GetStadiumAttributesOnQueryHandler(IStadiumDbQueryContext _db)
    : IQueryHandler<GetStadiumAttributesOnQuery, StadiumAttributesResult>
{
    public async Task<ErrorOr<StadiumAttributesResult>> HandleAsync(
        GetStadiumAttributesOnQuery query, CancellationToken cancellationToken = default)
    {
        var stadiumId = query.StadiumId.Value;
        var date      = query.Date;

        var stadium = await _db.Stadiums
            .Where(s => s.Id == stadiumId)
            .Select(s => new
            {
                s.Name,
                s.LocationCity,
                s.LocationState,
                s.LocationCountry,
                s.Orientation,
                s.Elevation,
                s.OpenedOn,
                s.ClosedOn,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (stadium is null)
            return StadiumErrors.NotFound(query.StadiumId);

        var wasActive = stadium.OpenedOn <= date
                     && (stadium.ClosedOn == null || stadium.ClosedOn.Value > date);

        if (!wasActive)
            return StadiumErrors.NotFound(query.StadiumId);

        var period = await _db.AttributePeriods
            .Where(p => p.StadiumId == stadiumId
                     && p.EffectiveFrom <= date
                     && (p.EffectiveTo == null || p.EffectiveTo.Value > date))
            .FirstOrDefaultAsync(cancellationToken);

        if (period is null)
            return StadiumErrors.NotFound(query.StadiumId);

        FieldDimensions? dimensions = null;
        if (period.DimensionsLeftField is not null
         && period.DimensionsCenter is not null
         && period.DimensionsRightField is not null)
        {
            dimensions = new FieldDimensions(
                period.DimensionsLeftField.Value,
                period.DimensionsCenter.Value,
                period.DimensionsRightField.Value,
                period.DimensionsLeftCenter,
                period.DimensionsRightCenter);
        }

        var location = stadium.LocationState is not null
            ? Location.WithState(stadium.LocationCity, stadium.LocationState, stadium.LocationCountry)
            : Location.WithoutState(stadium.LocationCity, stadium.LocationCountry);

        return new StadiumAttributesResult(
            Name:           stadium.Name,
            Location:       location,
            Type:           (RoofType)period.RoofType,
            Orientation:    (StadiumOrientation)stadium.Orientation,
            PlayingSurface: (PlayingSurfaceType)period.PlayingSurface,
            Elevation:      stadium.Elevation,
            Capacity:       period.Capacity,
            Dimensions:     dimensions);
    }
}
