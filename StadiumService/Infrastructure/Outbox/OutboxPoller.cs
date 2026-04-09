using System.Data;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using StadiumService.Infrastructure.Abstractions.Outbox;
using StadiumService.Infrastructure.Persistence;
using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumService.Infrastructure.Outbox;

/// <summary>
/// Claims pending outbox rows under <c>FOR UPDATE SKIP LOCKED</c> and dispatches each
/// inside the same transaction. Concurrent pollers (multi-replica deployments) cannot
/// fetch the same row twice — Postgres skips locked rows for the second caller. The
/// transaction is held open across the dispatch callbacks so the row stays locked
/// until either the publish succeeds (and we stamp <c>processed_at</c>) or fails
/// (and we leave the row for the next cycle).
/// </summary>
internal sealed class OutboxPoller(StadiumDbContext _context) : IOutboxPoller
{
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
                SELECT id, event_type, payload, occurred_at, processed_at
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
                // Leave processed_at null so the row is retried on the next cycle. We
                // continue with the next row in the batch — Postgres releases the lock
                // when the transaction commits at the end of the loop.
                continue;
            }

            await _context.OutboxMessages
                .Where(m => m.Id == row.Id)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(m => m.ProcessedAt, DateTimeOffset.UtcNow),
                    ct);
        }

        await tx.CommitAsync(ct);
    }
}
