using ErrorOr;

namespace SeasonService.Infrastructure.Abstractions;

/// <summary>
/// Implemented by repositories that hold aggregates in memory until the unit of work
/// asks them to flush their tracked state into the EF Core change tracker.
/// </summary>
public interface IPersistenceSynchronizer
{
    ErrorOr<Success> Synchronize();
}
