using Baseball.Contracts.League.V1;
using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Infrastructure.Abstractions;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using LeagueService.Presentation.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LeagueService.Presentation.GRPC.League.GetLeagueStructureOn;

public class GetLeagueStructureOnQueryHandler(
    ILeagueDbQueryContext _db,
    ITranslator<LeagueStructurePersistenceModel, LeagueStructure> _translator)
    : IQueryHandler<GetLeagueStructureOnQuery, GetLeagueStructureOnResponse>
{
    public async Task<ErrorOr<GetLeagueStructureOnResponse>> HandleAsync(
        GetLeagueStructureOnQuery query, CancellationToken cancellationToken = default)
    {
        var asOfDate = query.AsOfDate;

        var structure = await _db.LeagueStructures
            .Include(s => s.Conferences)
                .ThenInclude(c => c.Divisions)
            .FirstOrDefaultAsync(
                s => s.LeagueId == query.LeagueId
                  && s.EffectiveFrom <= asOfDate
                  && (s.EffectiveTo == null || s.EffectiveTo > asOfDate),
                cancellationToken);

        if (structure is null)
            return Error.NotFound("League.StructureNotFoundOnDate",
                $"No active structure found for league {query.LeagueId} on {asOfDate}.");

        return new GetLeagueStructureOnResponse { Structure = _translator.Translate(structure) };
    }
}
