using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Queries.Stadium.GetStadiumAttributePeriods;
using StadiumService.Application.Stadium;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Abstractions;

namespace StadiumService.Infrastructure.Queries.Stadium.GetStadiumAttributePeriods;

public class GetStadiumAttributePeriodsQueryHandler(IStadiumDbQueryContext _db)
    : IQueryHandler<GetStadiumAttributePeriodsQuery, IReadOnlyList<StadiumAttributePeriodResult>>
{
    public async Task<ErrorOr<IReadOnlyList<StadiumAttributePeriodResult>>> HandleAsync(
        GetStadiumAttributePeriodsQuery query, CancellationToken cancellationToken = default)
    {
        var stadiumId = query.StadiumId.Value;

        var exists = await _db.Stadiums
            .AnyAsync(s => s.Id == stadiumId, cancellationToken);

        if (!exists)
            return StadiumErrors.NotFound(query.StadiumId);

        var periods = await _db.AttributePeriods
            .Where(p => p.StadiumId == stadiumId)
            .OrderBy(p => p.EffectiveFrom)
            .ToListAsync(cancellationToken);

        var results = periods.Select(p =>
        {
            FieldDimensions? dims = null;
            if (p.DimensionsLeftField is not null
             && p.DimensionsCenter is not null
             && p.DimensionsRightField is not null)
            {
                dims = new FieldDimensions(
                    p.DimensionsLeftField.Value,
                    p.DimensionsCenter.Value,
                    p.DimensionsRightField.Value,
                    p.DimensionsLeftCenter,
                    p.DimensionsRightCenter);
            }

            return new StadiumAttributePeriodResult(
                PeriodId:      p.Id,
                EffectiveFrom: p.EffectiveFrom,
                EffectiveTo:   p.EffectiveTo,
                PlayingSurface: (PlayingSurfaceType)p.PlayingSurface,
                RoofType:      (RoofType)p.RoofType,
                Capacity:      p.Capacity,
                Dimensions:    dims);
        }).ToList();

        return results;
    }
}
