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

        var models = await source
            .Include(s => s.AttributePeriods)
            .ToListAsync(cancellationToken);

        var response = new GetAllStadiumsResponse();
        response.Stadiums.AddRange(models.Select(_translator.Translate));
        return response;
    }
}
