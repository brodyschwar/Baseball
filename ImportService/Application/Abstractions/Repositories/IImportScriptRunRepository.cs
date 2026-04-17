using ErrorOr;
using ImportService.Domain.ImportScriptRun;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Repositories;

public interface IImportScriptRunRepository : IRepository<ImportScriptRun, ImportScriptRunId>
{
    /// <summary>
    /// Returns the oldest <see cref="ImportScriptRunStatus.Pending"/> run, or null if none exists.
    /// Used by <c>ImportScriptRunner</c> to pick up work.
    /// </summary>
    Task<ImportScriptRun?> GetNextPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns true if a run with <see cref="ImportScriptRunStatus.Running"/> exists
    /// for the given <paramref name="scriptId"/>. Used to enforce single-concurrency per script.
    /// </summary>
    Task<bool> HasRunningRunAsync(string scriptId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all runs currently in <see cref="ImportScriptRunStatus.Running"/> state.
    /// Used on startup to recover runs orphaned by a previous service crash.
    /// All returned aggregates are tracked so <c>CommitAsync</c> will persist mutations.
    /// </summary>
    Task<IReadOnlyList<ImportScriptRun>> GetAllRunningAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImportScriptRun>> GetByScriptIdAsync(
        string scriptId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImportScriptRun>> GetPagedAsync(
        string? scriptId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        string? scriptId,
        string? status,
        CancellationToken cancellationToken = default);
}
