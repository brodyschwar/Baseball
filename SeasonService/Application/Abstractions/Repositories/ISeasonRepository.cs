using ErrorOr;
using SeasonService.Domain.ValueObjects;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Application.Abstractions.Repositories;

public interface ISeasonRepository : IRepository<DomainSeason, SeasonId>
{
    /// <summary>
    /// Returns true if a season exists for the given composite id without loading
    /// the aggregate. Used by <c>CreateSeason</c> to detect duplicates.
    /// </summary>
    Task<ErrorOr<bool>> ExistsAsync(SeasonId id, CancellationToken ct = default);
}
