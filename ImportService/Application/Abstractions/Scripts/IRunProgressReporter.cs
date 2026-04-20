namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// Bridges an executing <see cref="IScriptStep"/> to the SSE channel and the database.
/// Writes <see cref="ImportScriptProgressEvent"/> instances to the channel consumed by the
/// SSE endpoint and calls the matching aggregate mutators on a configurable flush interval
/// (every N items or M seconds) to avoid per-item DB writes.
/// </summary>
public interface IRunProgressReporter
{
    /// <summary>Call once the total item count is known (may be updated upward by later steps).</summary>
    ValueTask SetTotalAsync(int total, CancellationToken ct);

    /// <summary>
    /// Record the outcome of a single imported item. <paramref name="externalId"/> is the
    /// source-system identifier (e.g. MLB player ID, Retrosheet park ID) — pass <c>null</c>
    /// for steps that process items without a meaningful external ID.
    /// </summary>
    ValueTask RecordItemAsync(bool succeeded, string? externalId, string? errorMessage, CancellationToken ct);

    /// <summary>Post a free-text informational message to the SSE stream.</summary>
    ValueTask PostMessageAsync(string message, CancellationToken ct);
}
