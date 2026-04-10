using Baseball.Contracts.Season.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Infrastructure.Abstractions;

namespace SeasonService.Presentation.GRPC.Season.GetMostRecentSeason;

public class GetMostRecentSeasonQueryHandler(ISeasonDbQueryContext _db)
    : IQueryHandler<GetMostRecentSeasonQuery, GetMostRecentSeasonResponse>
{
    public async Task<ErrorOr<GetMostRecentSeasonResponse>> HandleAsync(
        GetMostRecentSeasonQuery query, CancellationToken cancellationToken = default)
    {
        // Find the highest year that has at least one scheduled game for this league.
        var maxYear = await _db.ScheduledGames
            .Where(g => g.LeagueId == query.LeagueId)
            .Select(g => (int?)g.Year)
            .MaxAsync(cancellationToken);

        return maxYear is null
            ? new GetMostRecentSeasonResponse { Found = false }
            : new GetMostRecentSeasonResponse { Year = maxYear.Value, Found = true };
    }
}
