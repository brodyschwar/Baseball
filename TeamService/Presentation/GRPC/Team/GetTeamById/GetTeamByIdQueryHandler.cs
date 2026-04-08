using Baseball.Contracts.Team.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Team;
using TeamService.Domain.ValueObjects;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.Abstractions;
using ProtoTeam = Baseball.Contracts.Team.V1.Team;

namespace TeamService.Presentation.GRPC.Team.GetTeamById;

public class GetTeamByIdQueryHandler(
    ITeamDbQueryContext _db,
    ITranslator<TeamPersistenceModel, ProtoTeam> _translator)
    : IQueryHandler<GetTeamByIdQuery, GetTeamByIdResponse>
{
    public async Task<ErrorOr<GetTeamByIdResponse>> HandleAsync(
        GetTeamByIdQuery query, CancellationToken cancellationToken = default)
    {
        var model = await _db.Teams
            .Include(t => t.IdentityPeriods)
            .Include(t => t.Aliases)
            .Include(t => t.ExternalIds)
            .FirstOrDefaultAsync(t => t.Id == query.TeamId, cancellationToken);

        if (model is null) return TeamErrors.NotFound(TeamId.FromGuid(query.TeamId));

        return new GetTeamByIdResponse { Team = _translator.Translate(model) };
    }
}
