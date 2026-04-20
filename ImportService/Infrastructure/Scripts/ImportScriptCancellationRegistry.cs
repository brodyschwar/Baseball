using System.Collections.Concurrent;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.ValueObjects;

namespace ImportService.Infrastructure.Scripts;

/// <summary>
/// Singleton registry of per-run <see cref="CancellationTokenSource"/> instances.
/// The runner registers a source when it begins executing a run and unregisters it on completion.
/// The cancel command handler calls <see cref="TryCancel"/> to signal the active runner.
/// </summary>
public sealed class ImportScriptCancellationRegistry : IImportScriptCancellationRegistry
{
    private readonly ConcurrentDictionary<ImportScriptRunId, CancellationTokenSource> _sources = new();

    /// <summary>
    /// Creates and registers a new <see cref="CancellationTokenSource"/> for the given run.
    /// Must be called by the runner before the run transitions to <c>Running</c>.
    /// </summary>
    public CancellationTokenSource Register(ImportScriptRunId runId)
    {
        var cts = new CancellationTokenSource();
        _sources[runId] = cts;
        return cts;
    }

    /// <inheritdoc/>
    public bool TryCancel(ImportScriptRunId runId)
    {
        if (_sources.TryGetValue(runId, out var cts))
        {
            cts.Cancel();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Removes and disposes the <see cref="CancellationTokenSource"/> for a run.
    /// Must be called by the runner in its <c>finally</c> block.
    /// </summary>
    public void Unregister(ImportScriptRunId runId)
    {
        if (_sources.TryRemove(runId, out var cts))
            cts.Dispose();
    }
}
