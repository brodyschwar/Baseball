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
        // Find the highest year that has a season record for this league.
        var maxYear = await _db.Seasons
            .Where(s => s.LeagueId == query.LeagueId)
            .Select(s => (int?)s.Year)
            .MaxAsync(cancellationToken);

        return maxYear is null
            ? new GetMostRecentSeasonResponse { Found = false }
            : new GetMostRecentSeasonResponse { Year = maxYear.Value, Found = true };
    }
}
