using Baseball.Messaging.Producer;
using ErrorOr;

namespace SeasonService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// A typed publish path for one outbox event type. Owns the contract type, the topic,
/// and the partition-key selector.
/// </summary>
public interface IOutboxRoute
{
    Task<ErrorOr<Success>> PublishAsync(
        OutboxMessage message,
        IEventPublisher publisher,
        CancellationToken ct = default);
}
