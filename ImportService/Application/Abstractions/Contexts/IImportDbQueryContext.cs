using ImportService.Application.Models;

namespace ImportService.Application.Abstractions.Contexts;

/// <summary>
/// Read-side DbContext abstraction used by query handlers.
/// Implementations must return AsNoTracking queryables so query handlers cannot
/// pollute the EF change tracker.
/// </summary>
public interface IImportDbQueryContext
{
    IQueryable<ImportJobDto> ImportJobs { get; }

    /// <summary>
    /// Returns a paged result of rows for a job, filtered and projected in a single
    /// server-side query. Filtering must happen before projection to satisfy EF Core's
    /// LINQ translation requirements.
    /// </summary>
    Task<(int TotalCount, List<ImportRowDto> Items)> GetJobRowsPagedAsync(
        Guid jobId, string? status, int page, int pageSize, CancellationToken ct);

    /// <summary>Returns a projected <see cref="ImportJobDto"/> for the given job ID, or null if not found.</summary>
    Task<ImportJobDto?> GetJobByIdAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Returns IDs of all jobs where Status = "Pending" and AllOrNothing = true.
    /// Exposes a filtered query against the raw persistence model so EF Core can
    /// translate the predicate without having to push it through a constructor projection.
    /// </summary>
    Task<List<Guid>> GetPendingAllOrNothingJobIdsAsync(CancellationToken ct);

    /// <summary>
    /// Returns IDs of all jobs where Status = "Pending" and AllOrNothing = false.
    /// These jobs need to be transitioned to Processing before the worker can pick up their rows.
    /// </summary>
    Task<List<Guid>> GetPendingNormalJobIdsAsync(CancellationToken ct);
}
