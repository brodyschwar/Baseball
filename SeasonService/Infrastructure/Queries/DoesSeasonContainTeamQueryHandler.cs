using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Queries;
using SeasonService.Infrastructure.Abstractions;

namespace SeasonService.Infrastructure.Queries;

public class DoesSeasonContainTeamQueryHandler(
    ISeasonDbQueryContext _context)
    : IQueryHandler<DoesSeasonContainTeamQuery, bool>
{
    public async Task<ErrorOr<bool>> HandleAsync(
        DoesSeasonContainTeamQuery query, CancellationToken cancellationToken = default)
    {
        var exists = await _context.TeamSeasons.AnyAsync(
            ts => ts.LeagueId == query.SeasonId.LeagueId.Value
               && ts.Year     == query.SeasonId.Year
               && ts.TeamId   == query.TeamId.Value,
            cancellationToken);

        return exists;
    }
}
