using ErrorOr;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Queries.Team.FindTeamByExternalId;
using TeamService.Domain.ValueObjects;
using TeamService.Infrastructure.Abstractions;

namespace TeamService.Infrastructure.Queries.Team.FindTeamByExternalId;

public class FindTeamByExternalIdQueryHandler(ITeamDbQueryContext _db)
    : IQueryHandler<FindTeamByExternalIdQuery, FindTeamByExternalIdResult>
{
    public async Task<ErrorOr<FindTeamByExternalIdResult>> HandleAsync(
        FindTeamByExternalIdQuery query, CancellationToken cancellationToken = default)
    {
        var sourceInt = (int)query.Source;
        var teamId = await _db.TeamExternalIds
            .Where(e => e.Source == sourceInt && e.Value == query.Value)
            .Select(e => (Guid?)e.TeamId)
            .FirstOrDefaultAsync(cancellationToken);

        return new FindTeamByExternalIdResult(
            teamId.HasValue ? TeamId.FromGuid(teamId.Value) : null);
    }
}
