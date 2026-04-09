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
/// Projection query: checks active-on-date first, then projects physical attributes.
/// Returns NOT_FOUND if the stadium does not exist or was not active on the given date.
/// NOTE: returns the current record — no intra-lifetime attribute history is tracked.
/// </summary>
public class GetStadiumAttributesOnQueryHandler(IStadiumDbQueryContext _db)
    : IQueryHandler<GetStadiumAttributesOnQuery, StadiumAttributesResult>
{
    public async Task<ErrorOr<StadiumAttributesResult>> HandleAsync(
        GetStadiumAttributesOnQuery query, CancellationToken cancellationToken = default)
    {
        var stadiumId = query.StadiumId.Value;
        var date = query.Date;

        var model = await _db.Stadiums
            .Where(s => s.Id == stadiumId)
            .FirstOrDefaultAsync(cancellationToken);

        if (model is null)
            return StadiumErrors.NotFound(query.StadiumId);

        var wasActive = model.OpenedOn <= date
                     && (model.ClosedOn == null || model.ClosedOn.Value > date);

        if (!wasActive)
            return StadiumErrors.NotFound(query.StadiumId);

        FieldDimensions? dimensions = null;
        if (model.DimensionsLeftField is not null
         && model.DimensionsCenter is not null
         && model.DimensionsRightField is not null)
        {
            dimensions = new FieldDimensions(
                model.DimensionsLeftField.Value,
                model.DimensionsCenter.Value,
                model.DimensionsRightField.Value,
                model.DimensionsLeftCenter,
                model.DimensionsRightCenter);
        }

        return new StadiumAttributesResult(
            Name:           model.Name,
            Location:       model.LocationState is not null
                                ? Location.WithState(model.LocationCity, model.LocationState, model.LocationCountry)
                                : Location.WithoutState(model.LocationCity, model.LocationCountry),
            Type:           (StadiumType)model.Type,
            Orientation:    (StadiumOrientation)model.Orientation,
            PlayingSurface: (PlayingSurfaceType)model.PlayingSurface,
            Elevation:      model.Elevation,
            Capacity:       model.Capacity,
            Dimensions:     dimensions);
    }
}
