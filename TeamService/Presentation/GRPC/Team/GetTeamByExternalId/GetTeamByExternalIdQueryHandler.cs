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
        var teamId = await _db.TeamExternalIds
            .Where(e => e.Source == sourceInt && e.Value == query.Value)
            .Select(e => (Guid?)e.TeamId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!teamId.HasValue)
            return Error.NotFound(
                "Team.NotFound",
                $"No team found with external id ({query.Source}, {query.Value}).");

        var model = await _db.Teams
            .Where(t => t.Id == teamId.Value)
            .Include(t => t.IdentityPeriods)
            .Include(t => t.Aliases)
            .Include(t => t.ExternalIds)
            .FirstOrDefaultAsync(cancellationToken);

        if (model is null)
            return Error.NotFound(
                "Team.NotFound",
                $"External id ({query.Source}, {query.Value}) is registered but the team record is missing.");

        return new GetTeamByExternalIdResponse { Team = _translator.Translate(model) };
    }
}
