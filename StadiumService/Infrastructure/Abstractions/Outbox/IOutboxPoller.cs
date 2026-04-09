using ErrorOr;

namespace StadiumService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Claims a batch of pending outbox rows under a row-level lock and dispatches each
/// one through the supplied callback. The claim, the dispatch, and the
/// <c>processed_at</c> stamp all happen inside the same transaction so concurrent
/// pollers (multi-replica deployments) cannot fetch the same row twice.
/// </summary>
public interface IOutboxPoller
{
    Task ProcessBatchAsync(
        int batchSize,
        Func<OutboxMessage, CancellationToken, Task<ErrorOr<Success>>> dispatchAsync,
        CancellationToken ct = default);
}
