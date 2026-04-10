using Baseball.Contracts.Season.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Presentation.Extensions;

namespace SeasonService.Presentation.GRPC.Season.GetTeamSchedule;

public class GetTeamScheduleQueryHandler(ISeasonDbQueryContext _db)
    : IQueryHandler<GetTeamScheduleQuery, GetTeamScheduleResponse>
{
    public async Task<ErrorOr<GetTeamScheduleResponse>> HandleAsync(
        GetTeamScheduleQuery query, CancellationToken cancellationToken = default)
    {
        var q = _db.ScheduledGames
            .Where(g => g.LeagueId == query.LeagueId
                     && g.Year     == query.Year
                     && (g.HomeTeamId == query.TeamId || g.AwayTeamId == query.TeamId));

        if (query.GameTypeFilter.HasValue)
            q = q.Where(g => g.GameType == (int)query.GameTypeFilter.Value);

        var games = await q.ToListAsync(cancellationToken);

        var response = new GetTeamScheduleResponse();
        response.Games.AddRange(games.Select(g => g.ToProto()));
        return response;
    }
}
