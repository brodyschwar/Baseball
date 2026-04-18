using Baseball.Contracts.Stadium.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Stadium;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Abstractions;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Presentation.Abstractions;
using ProtoStadium = Baseball.Contracts.Stadium.V1.Stadium;

namespace StadiumService.Presentation.GRPC.Stadium.GetStadiumById;

public class GetStadiumByIdQueryHandler(
    IStadiumDbQueryContext _db,
    ITranslator<StadiumPersistenceModel, ProtoStadium> _translator)
    : IQueryHandler<GetStadiumByIdQuery, GetStadiumByIdResponse>
{
    public async Task<ErrorOr<GetStadiumByIdResponse>> HandleAsync(
        GetStadiumByIdQuery query, CancellationToken cancellationToken = default)
    {
        var model = await _db.Stadiums
            .Include(s => s.ExternalIds)
            .Include(s => s.AttributePeriods)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == query.StadiumId, cancellationToken);

        if (model is null)
            return StadiumErrors.NotFound(StadiumId.FromGuid(query.StadiumId));

        return new GetStadiumByIdResponse { Stadium = _translator.Translate(model) };
    }
}
