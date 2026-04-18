using Baseball.Contracts.Stadium.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Infrastructure.Abstractions;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Presentation.Abstractions;
using ProtoStadium = Baseball.Contracts.Stadium.V1.Stadium;

namespace StadiumService.Presentation.GRPC.Stadium.GetStadiumsByIds;

public class GetStadiumsByIdsQueryHandler(
    IStadiumDbQueryContext _db,
    ITranslator<StadiumPersistenceModel, ProtoStadium> _translator)
    : IQueryHandler<GetStadiumsByIdsQuery, GetStadiumsByIdsResponse>
{
    public async Task<ErrorOr<GetStadiumsByIdsResponse>> HandleAsync(
        GetStadiumsByIdsQuery query, CancellationToken cancellationToken = default)
    {
        var ids = query.StadiumIds;

        var models = await _db.Stadiums
            .Include(s => s.ExternalIds)
            .Include(s => s.AttributePeriods)
            .AsSplitQuery()
            .Where(s => ids.Contains(s.Id))
            .ToListAsync(cancellationToken);

        var response = new GetStadiumsByIdsResponse();
        response.Stadiums.AddRange(models.Select(_translator.Translate));
        return response;
    }
}
