using Baseball.Contracts.Team.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.Abstractions;
using ProtoTeam = Baseball.Contracts.Team.V1.Team;

namespace TeamService.Presentation.GRPC.Team.GetTeamByExternalId;

public class GetTeamByExternalIdQueryHandler(
    ITeamDbQueryContext _db,
    ITranslator<TeamPersistenceModel, ProtoTeam> _translator)
    : IQueryHandler<GetTeamByExternalIdQuery, GetTeamByExternalIdResponse>
{
    public async Task<ErrorOr<GetTeamByExternalIdResponse>> HandleAsync(
        GetTeamByExternalIdQuery query, CancellationToken cancellationToken = default)
    {
        var sourceInt = (int)query.Source;
        var model = await _db.Teams
            .Where(t => t.ExternalIds.Any(e => e.Source == sourceInt && e.Value == query.Value))
            .Include(t => t.IdentityPeriods)
            .Include(t => t.Aliases)
            .Include(t => t.ExternalIds)
            .FirstOrDefaultAsync(cancellationToken);

        if (model is null)
            return Error.NotFound(
                "Team.NotFound",
                $"No team found with external id ({query.Source}, {query.Value}).");

        return new GetTeamByExternalIdResponse { Team = _translator.Translate(model) };
    }
}
