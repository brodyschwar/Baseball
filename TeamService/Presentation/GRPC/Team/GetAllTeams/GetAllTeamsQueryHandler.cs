using Baseball.Contracts.Team.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Infrastructure.Abstractions;
using TeamService.Presentation.GRPC.Team.Translators;

namespace TeamService.Presentation.GRPC.Team.GetAllTeams;

public class GetAllTeamsQueryHandler(ITeamDbQueryContext _db)
    : IQueryHandler<GetAllTeamsQuery, GetAllTeamsResponse>
{
    public async Task<ErrorOr<GetAllTeamsResponse>> HandleAsync(
        GetAllTeamsQuery query, CancellationToken cancellationToken = default)
    {
        var periodsQuery = query.AsOfDate.HasValue
            ? _db.IdentityPeriods.Where(p =>
                p.EffectiveFrom <= query.AsOfDate.Value &&
                (p.EffectiveTo == null || p.EffectiveTo > query.AsOfDate.Value))
            : _db.IdentityPeriods.Where(p => p.EffectiveTo == null);

        var periods = await periodsQuery.ToListAsync(cancellationToken);

        var response = new GetAllTeamsResponse();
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
