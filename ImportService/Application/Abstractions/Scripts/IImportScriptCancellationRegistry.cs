using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// Allows the cancel command handler to signal cancellation of an actively executing script run
/// without taking a dependency on Infrastructure types.
/// The runner registers a <see cref="CancellationTokenSource"/> when it starts a run and
/// unregisters it when the run finishes.
/// </summary>
public interface IImportScriptCancellationRegistry
{
    /// <summary>
    /// Signals cancellation of the given run.
    /// Returns <c>true</c> if a live token was found and cancelled; <c>false</c> if the run is
    /// not currently executing (already completed, not yet started, or already cancelled).
    /// </summary>
    bool TryCancel(ImportScriptRunId runId);
}
