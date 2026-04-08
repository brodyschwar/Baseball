using Baseball.Contracts.Team.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.Abstractions;
using ProtoTeam = Baseball.Contracts.Team.V1.Team;

namespace TeamService.Presentation.GRPC.Team.GetTeamsByIds;

public class GetTeamsByIdsQueryHandler(
    ITeamDbQueryContext _db,
    ITranslator<TeamPersistenceModel, ProtoTeam> _translator)
    : IQueryHandler<GetTeamsByIdsQuery, GetTeamsByIdsResponse>
{
    public async Task<ErrorOr<GetTeamsByIdsResponse>> HandleAsync(
        GetTeamsByIdsQuery query, CancellationToken cancellationToken = default)
    {
        var ids = query.TeamIds.ToArray();
        var models = await _db.Teams
            .Where(t => ids.Contains(t.Id))
            .Include(t => t.IdentityPeriods)
            .Include(t => t.Aliases)
            .Include(t => t.ExternalIds)
            .ToListAsync(cancellationToken);

        var response = new GetTeamsByIdsResponse();
        response.Teams.AddRange(models.Select(_translator.Translate));
        return response;
    }
}
