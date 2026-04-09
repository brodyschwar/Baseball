using Baseball.Contracts.League.V1;
using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Infrastructure.Abstractions;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using LeagueService.Presentation.Abstractions;
using Microsoft.EntityFrameworkCore;
using ProtoLeague = Baseball.Contracts.League.V1.League;

namespace LeagueService.Presentation.GRPC.League.GetLeagueById;

public class GetLeagueByIdQueryHandler(
    ILeagueDbQueryContext _db,
    ITranslator<LeaguePersistenceModel, ProtoLeague> _translator)
    : IQueryHandler<GetLeagueByIdQuery, GetLeagueByIdResponse>
{
    public async Task<ErrorOr<GetLeagueByIdResponse>> HandleAsync(
        GetLeagueByIdQuery query, CancellationToken cancellationToken = default)
    {
        var model = await _db.Leagues
            .Include(l => l.Structures)
                .ThenInclude(s => s.Conferences)
                    .ThenInclude(c => c.Divisions)
            .Include(l => l.ExternalIds)
            .FirstOrDefaultAsync(l => l.Id == query.LeagueId, cancellationToken);

        if (model is null)
            return Error.NotFound("League.NotFound", $"League {query.LeagueId} was not found.");

        return new GetLeagueByIdResponse { League = _translator.Translate(model) };
    }
}
