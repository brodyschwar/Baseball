using Baseball.Contracts.Season.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Presentation.Extensions;

namespace SeasonService.Presentation.GRPC.Season.GetTeamSeason;

public class GetTeamSeasonQueryHandler(ISeasonDbQueryContext _db)
    : IQueryHandler<GetTeamSeasonQuery, GetTeamSeasonResponse>
{
    public async Task<ErrorOr<GetTeamSeasonResponse>> HandleAsync(
        GetTeamSeasonQuery query, CancellationToken cancellationToken = default)
    {
        var teamSeason = await _db.TeamSeasons
            .FirstOrDefaultAsync(
                ts => ts.TeamId == query.TeamId
                   && ts.LeagueId == query.LeagueId
                   && ts.Year == query.Year,
                cancellationToken);

        if (teamSeason is null)
            return Error.NotFound("TeamSeason.NotFound",
                $"Team {query.TeamId} is not enrolled in season ({query.LeagueId}, {query.Year}).");

        var games = await _db.ScheduledGames
            .Where(g => g.LeagueId == query.LeagueId
                     && g.Year     == query.Year
                     && (g.HomeTeamId == query.TeamId || g.AwayTeamId == query.TeamId))
            .ToListAsync(cancellationToken);

        var response = new GetTeamSeasonResponse
        {
            TeamSeason = teamSeason.ToProto()
        };
        response.Games.AddRange(games.Select(g => g.ToProto()));
        return response;
    }
}
