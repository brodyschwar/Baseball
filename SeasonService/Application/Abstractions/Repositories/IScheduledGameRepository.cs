using ErrorOr;
using SeasonService.Domain.ValueObjects;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonService.Application.Abstractions.Repositories;

public interface IScheduledGameRepository : IRepository<DomainGame, ScheduledGameId>
{
    /// <summary>
    /// Returns true if at least one non-cancelled game exists in the season for the
    /// given team (home or away). Used by <c>RemoveTeamFromSeason</c> to prevent
    /// orphaning scheduled games.
    /// </summary>
    Task<ErrorOr<bool>> AnyGamesForTeamInSeasonAsync(
        TeamId teamId, SeasonId seasonId, CancellationToken ct = default);
}
