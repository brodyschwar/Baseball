using Baseball.Contracts.Season.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Presentation.Extensions;

namespace SeasonService.Presentation.GRPC.Season.GetGamesOnDate;

public class GetGamesOnDateQueryHandler(ISeasonDbQueryContext _db)
    : IQueryHandler<GetGamesOnDateQuery, GetGamesOnDateResponse>
{
    public async Task<ErrorOr<GetGamesOnDateResponse>> HandleAsync(
        GetGamesOnDateQuery query, CancellationToken cancellationToken = default)
    {
        // Filter by a UTC-day window. The functional index ix_scheduled_games_date
        // on (league_id, year, (scheduled_at::date)) covers this query on PostgreSQL.
        var dayStart = new DateTimeOffset(
            query.Date.Year, query.Date.Month, query.Date.Day, 0, 0, 0, TimeSpan.Zero);
        var dayEnd = dayStart.AddDays(1);

        var games = await _db.ScheduledGames
            .Where(g => g.LeagueId    == query.LeagueId
                     && g.Year        == query.Year
                     && g.ScheduledAt >= dayStart
                     && g.ScheduledAt <  dayEnd)
            .ToListAsync(cancellationToken);

        var response = new GetGamesOnDateResponse();
        response.Games.AddRange(games.Select(g => g.ToProto()));
        return response;
    }
}
