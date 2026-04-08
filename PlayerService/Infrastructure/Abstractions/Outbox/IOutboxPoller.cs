namespace PlayerService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Reads pending outbox rows and marks them processed after dispatch.
/// </summary>
public interface IOutboxPoller
{
    Task<IReadOnlyList<OutboxMessage>> FetchPendingAsync(int batchSize, CancellationToken ct = default);
    Task MarkProcessedAsync(Guid messageId, CancellationToken ct = default);
}
