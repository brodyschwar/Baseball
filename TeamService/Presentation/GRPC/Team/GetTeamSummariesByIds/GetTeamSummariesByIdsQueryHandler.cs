using Baseball.Contracts.Team.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Infrastructure.Abstractions;
using TeamService.Presentation.GRPC.Team.Translators;

namespace TeamService.Presentation.GRPC.Team.GetTeamSummariesByIds;

public class GetTeamSummariesByIdsQueryHandler(ITeamDbQueryContext _db)
    : IQueryHandler<GetTeamSummariesByIdsQuery, GetTeamSummariesByIdsResponse>
{
    public async Task<ErrorOr<GetTeamSummariesByIdsResponse>> HandleAsync(
        GetTeamSummariesByIdsQuery query, CancellationToken cancellationToken = default)
    {
        var ids = query.TeamIds.ToArray();
        var periods = await _db.IdentityPeriods
            .Where(p => ids.Contains(p.TeamId) && p.EffectiveTo == null)
            .ToListAsync(cancellationToken);

        var response = new GetTeamSummariesByIdsResponse();
        foreach (var p in periods)
        {
            var city     = p.City ?? string.Empty;
            var fullName = TeamNameFormatter.GetFullName(city, p.Nickname);
            response.Teams.Add(new TeamSummary
            {
                TeamId              = p.TeamId.ToString(),
                CurrentFullName     = fullName,
                CurrentAbbreviation = p.Abbreviation,
                CurrentCity         = city,
                CurrentNickname     = p.Nickname
            });
        }
        return response;
    }
}
