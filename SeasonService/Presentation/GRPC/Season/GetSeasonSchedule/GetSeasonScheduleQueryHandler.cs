using Baseball.Contracts.Season.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Presentation.Extensions;

namespace SeasonService.Presentation.GRPC.Season.GetSeasonSchedule;

public class GetSeasonScheduleQueryHandler(ISeasonDbQueryContext _db)
    : IQueryHandler<GetSeasonScheduleQuery, GetSeasonScheduleResponse>
{
    public async Task<ErrorOr<GetSeasonScheduleResponse>> HandleAsync(
        GetSeasonScheduleQuery query, CancellationToken cancellationToken = default)
    {
        var q = _db.ScheduledGames
            .Where(g => g.LeagueId == query.LeagueId && g.Year == query.Year);

        if (query.GameTypeFilter.HasValue)
            q = q.Where(g => g.GameType == (int)query.GameTypeFilter.Value);

        var games = await q.ToListAsync(cancellationToken);

        var response = new GetSeasonScheduleResponse();
        response.Games.AddRange(games.Select(g => g.ToProto()));
        return response;
    }
}
