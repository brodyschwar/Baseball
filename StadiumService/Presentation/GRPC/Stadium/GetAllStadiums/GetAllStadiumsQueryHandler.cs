using Baseball.Contracts.Stadium.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Infrastructure.Abstractions;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Presentation.Abstractions;

namespace StadiumService.Presentation.GRPC.Stadium.GetAllStadiums;

public class GetAllStadiumsQueryHandler(
    IStadiumDbQueryContext _db,
    ITranslator<StadiumPersistenceModel, StadiumSummary> _translator)
    : IQueryHandler<GetAllStadiumsQuery, GetAllStadiumsResponse>
{
    public async Task<ErrorOr<GetAllStadiumsResponse>> HandleAsync(
        GetAllStadiumsQuery query, CancellationToken cancellationToken = default)
    {
        var source = query.IncludeClosedStadiums
            ? _db.Stadiums
            : _db.Stadiums.Where(s => s.ClosedOn == null);

        var stadiums = await source.ToListAsync(cancellationToken);

        var stadiumIds = stadiums.ConvertAll(s => s.Id);
        var openPeriods = await _db.AttributePeriods
            .Where(p => stadiumIds.Contains(p.StadiumId) && p.EffectiveTo == null)
            .ToListAsync(cancellationToken);

        var openPeriodByStadiumId = openPeriods.ToDictionary(p => p.StadiumId);
        foreach (var stadium in stadiums)
            if (openPeriodByStadiumId.TryGetValue(stadium.Id, out var period))
                stadium.AttributePeriods.Add(period);

        var response = new GetAllStadiumsResponse();
        response.Stadiums.AddRange(stadiums.Select(_translator.Translate));
        return response;
    }
}
