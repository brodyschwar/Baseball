using Microsoft.EntityFrameworkCore;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Abstractions.Outbox;

namespace PlayerService.Infrastructure.Outbox;

/// <summary>
/// Queries the <c>outbox_messages</c> table for pending rows and stamps
/// <c>processed_at</c> after successful dispatch.
/// </summary>
internal sealed class OutboxPoller(IPlayerDbContext _context) : IOutboxPoller
{
    public async Task<IReadOnlyList<OutboxMessage>> FetchPendingAsync(
        int batchSize,
        CancellationToken ct = default)
    {
        return await _context.OutboxMessages
            .AsNoTracking()
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.OccurredAt)
            .Take(batchSize)
            .Select(m => new OutboxMessage(m.Id, m.EventType, m.Payload, m.OccurredAt))
            .ToListAsync(ct);
    }

    public async Task MarkProcessedAsync(Guid messageId, CancellationToken ct = default)
    {
        await _context.OutboxMessages
            .Where(m => m.Id == messageId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(m => m.ProcessedAt, DateTimeOffset.UtcNow),
                ct);
    }
}
