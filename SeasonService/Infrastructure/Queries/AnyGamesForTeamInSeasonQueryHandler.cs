using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Queries;
using SeasonService.Domain.Enums;
using SeasonService.Infrastructure.Abstractions;

namespace SeasonService.Infrastructure.Queries;

public class AnyGamesForTeamInSeasonQueryHandler(
    ISeasonDbQueryContext _context)
    : IQueryHandler<AnyGamesForTeamInSeasonQuery, bool>
{
    public async Task<ErrorOr<bool>> HandleAsync(
        AnyGamesForTeamInSeasonQuery query, CancellationToken cancellationToken = default)
    {
        var exists = await _context.ScheduledGames.AnyAsync(
            g => g.LeagueId == query.SeasonId.LeagueId.Value
              && g.Year     == query.SeasonId.Year
              && (g.HomeTeamId == query.TeamId.Value || g.AwayTeamId == query.TeamId.Value)
              && g.Status   != (int)GameStatus.Cancelled,
            cancellationToken);

        return exists;
    }
}
