using System.Data;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using TeamService.Infrastructure.Abstractions.Outbox;
using TeamService.Infrastructure.Persistence;
using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Outbox;

/// <summary>
/// Claims pending outbox rows under <c>FOR UPDATE SKIP LOCKED</c> and dispatches each
/// inside the same transaction. Concurrent pollers (multi-replica deployments) cannot
/// fetch the same row twice — Postgres skips locked rows for the second caller. The
/// transaction is held open across the dispatch callbacks so the row stays locked
/// until either the publish succeeds (and we stamp <c>processed_at</c>) or fails
/// (and we leave the row for the next cycle).
/// </summary>
internal sealed class OutboxPoller(
    TeamDbContext _context,
    ILogger<OutboxPoller> _logger) : IOutboxPoller
{
    /// <summary>
    /// A message that fails dispatch this many times is dead-lettered: it is marked
    /// processed (so it is never retried again) and logged at error level with its full
    /// payload so it can be recovered manually or replayed via the DLQ.
    /// </summary>
    private const int MaxRetries = 5;

    public async Task ProcessBatchAsync(
        int batchSize,
        Func<OutboxMessage, CancellationToken, Task<ErrorOr<Success>>> dispatchAsync,
        CancellationToken ct = default)
    {
        await using IDbContextTransaction tx = await _context.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

        // FOR UPDATE SKIP LOCKED is the standard pattern for safe concurrent queue
        // consumers in Postgres. Each poller instance gets a disjoint slice of rows.
        var rows = await _context.OutboxMessages
            .FromSqlRaw(
                """
                SELECT id, event_type, payload, occurred_at, processed_at, retry_count
                FROM outbox_messages
                WHERE processed_at IS NULL
                ORDER BY occurred_at
                LIMIT {0}
                FOR UPDATE SKIP LOCKED
                """,
                batchSize)
            .AsNoTracking()
            .ToListAsync(ct);

        if (rows.Count == 0)
        {
            await tx.CommitAsync(ct);
            return;
        }

        foreach (var row in rows)
        {
            ct.ThrowIfCancellationRequested();

            var message = new OutboxMessage(row.Id, row.EventType, row.Payload, row.OccurredAt);
            var dispatchResult = await dispatchAsync(message, ct);

            if (dispatchResult.IsError)
            {
                var newRetryCount = row.RetryCount + 1;

                if (newRetryCount >= MaxRetries)
                {
                    // Dead-letter: mark processed so this row is never retried again.
                    // Log at error with the full payload so it can be recovered manually.
                    _logger.LogError(
                        "Outbox message {MessageId} (eventType={EventType}) has failed {RetryCount} times " +
                        "and will not be retried. Payload: {Payload}",
                        row.Id, row.EventType, newRetryCount, row.Payload);

                    await _context.OutboxMessages
                        .Where(m => m.Id == row.Id)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(m => m.RetryCount, newRetryCount)
                            .SetProperty(m => m.ProcessedAt, DateTimeOffset.UtcNow),
                            ct);
                }
                else
                {
                    // Transient failure — increment retry count and leave processed_at null
                    // so the row is picked up again on the next poll cycle.
                    await _context.OutboxMessages
                        .Where(m => m.Id == row.Id)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(m => m.RetryCount, newRetryCount),
                            ct);
                }

                continue;
            }

            // ExecuteUpdateAsync generates a raw SQL UPDATE that runs outside the EF change
            // tracker. This is intentional and safe here because rows are loaded with
            // AsNoTracking() above — there is no tracked entity for EF to conflict with.
            await _context.OutboxMessages
                .Where(m => m.Id == row.Id)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(m => m.ProcessedAt, DateTimeOffset.UtcNow),
                    ct);
        }

        await tx.CommitAsync(ct);
    }
}
