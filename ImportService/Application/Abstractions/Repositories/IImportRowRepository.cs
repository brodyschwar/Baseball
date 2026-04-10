using ErrorOr;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Repositories;

public interface IImportRowRepository : IRepository<ImportRow, ImportRowId>
{
    Task<ErrorOr<Success>> AddRangeAsync(
        IEnumerable<ImportRow> rows,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all rows for a job, optionally filtered by status.
    /// </summary>
    Task<IReadOnlyList<ImportRow>> GetByJobIdAsync(
        ImportJobId jobId,
        ImportRowStatus? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns up to <paramref name="batchSize"/> pending rows ordered by entity priority then created_at.
    /// Skips rows at priority N while rows at any priority &lt; N are still Pending or Processing.
    /// Only returns rows belonging to jobs in Processing status.
    /// </summary>
    Task<IReadOnlyList<ImportRow>> GetPendingBatchAsync(
        int batchSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all pending rows for a specific job (used by the all-or-nothing validation pass).
    /// </summary>
    Task<IReadOnlyList<ImportRow>> GetAllPendingForJobAsync(
        ImportJobId jobId,
        CancellationToken cancellationToken = default);
}
