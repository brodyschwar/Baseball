using ImportService.Application.Models;

namespace ImportService.Application.Abstractions.Repositories;

public interface IImportScriptRunItemRepository
{
    /// <summary>
    /// Returns a paged list of item rows for the given run, optionally filtered by
    /// <paramref name="succeeded"/> and <paramref name="stepIndex"/>.
    /// </summary>
    Task<(int TotalCount, List<ImportScriptRunItemDto> Items)> GetPagedAsync(
        Guid runId,
        bool? succeeded,
        int? stepIndex,
        int page,
        int pageSize,
        CancellationToken ct);

    /// <summary>
    /// Bulk-deletes item rows for the given run. If <paramref name="succeeded"/> is specified,
    /// only rows with that outcome are deleted; otherwise all rows for the run are deleted.
    /// </summary>
    Task ClearAsync(Guid runId, bool? succeeded, CancellationToken ct);
}
