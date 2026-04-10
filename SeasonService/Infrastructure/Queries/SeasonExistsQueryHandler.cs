using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Queries;
using SeasonService.Infrastructure.Abstractions;

namespace SeasonService.Infrastructure.Queries;

public class SeasonExistsQueryHandler(
    ISeasonDbQueryContext _context)
    : IQueryHandler<SeasonExistsQuery, bool>
{
    public async Task<ErrorOr<bool>> HandleAsync(
        SeasonExistsQuery query, CancellationToken cancellationToken = default)
    {
        var exists = await _context.Seasons.AnyAsync(
            s => s.LeagueId == query.SeasonId.LeagueId.Value
              && s.Year     == query.SeasonId.Year,
            cancellationToken);

        return exists;
    }
}
