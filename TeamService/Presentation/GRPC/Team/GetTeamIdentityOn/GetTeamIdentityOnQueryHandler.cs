using Baseball.Contracts.Team.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.Abstractions;
using ProtoTeamIdentityPeriod = Baseball.Contracts.Team.V1.TeamIdentityPeriod;

namespace TeamService.Presentation.GRPC.Team.GetTeamIdentityOn;

/// <summary>
/// Primary read path for historical consumers (Season Service, Game Data Service).
/// Uses the compound index on <c>(team_id, effective_from)</c> and the partial index
/// on <c>(team_id) WHERE effective_to IS NULL</c> for performance.
/// </summary>
public class GetTeamIdentityOnQueryHandler(
    ITeamDbQueryContext _db,
    ITranslator<TeamIdentityPeriodPersistenceModel, ProtoTeamIdentityPeriod> _translator)
    : IQueryHandler<GetTeamIdentityOnQuery, GetTeamIdentityOnResponse>
{
    public async Task<ErrorOr<GetTeamIdentityOnResponse>> HandleAsync(
        GetTeamIdentityOnQuery query, CancellationToken cancellationToken = default)
    {
        var period = await _db.IdentityPeriods
            .Where(p => p.TeamId == query.TeamId
                     && p.EffectiveFrom <= query.Date
                     && (p.EffectiveTo == null || p.EffectiveTo > query.Date))
            .FirstOrDefaultAsync(cancellationToken);

        if (period is null)
            return Error.NotFound(
                "Team.IdentityNotFound",
                $"No identity found for team '{query.TeamId}' on date '{query.Date:yyyy-MM-dd}'.");

        return new GetTeamIdentityOnResponse { Period = _translator.Translate(period) };
    }
}
