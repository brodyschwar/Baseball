using Baseball.Contracts.Season.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Infrastructure.Abstractions;

namespace SeasonService.Presentation.GRPC.Season.ListSeasonsByLeague;

public class ListSeasonsByLeagueQueryHandler(ISeasonDbQueryContext _db)
    : IQueryHandler<ListSeasonsByLeagueQuery, ListSeasonsByLeagueResponse>
{
    public async Task<ErrorOr<ListSeasonsByLeagueResponse>> HandleAsync(
        ListSeasonsByLeagueQuery query, CancellationToken cancellationToken = default)
    {
        var summaries = await _db.Seasons
            .Where(s => s.LeagueId == query.LeagueId)
            .OrderBy(s => s.Year)
            .Select(s => new SeasonSummary
            {
                LeagueId  = s.LeagueId.ToString(),
                Year      = s.Year,
                TeamCount = s.TeamSeasons.Count()
            })
            .ToListAsync(cancellationToken);

        var response = new ListSeasonsByLeagueResponse();
        response.Seasons.AddRange(summaries);
        return response;
    }
}
