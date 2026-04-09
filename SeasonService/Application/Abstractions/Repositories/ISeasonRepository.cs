using ErrorOr;
using SeasonService.Domain.Season;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Abstractions.Repositories;

public interface ISeasonRepository : IRepository<Season, SeasonId>
{
    /// <summary>
    /// Returns true if a season exists for the given composite id without loading
    /// the aggregate. Used by <c>CreateSeason</c> to detect duplicates.
    /// </summary>
    Task<ErrorOr<bool>> ExistsAsync(SeasonId id, CancellationToken ct = default);
}
