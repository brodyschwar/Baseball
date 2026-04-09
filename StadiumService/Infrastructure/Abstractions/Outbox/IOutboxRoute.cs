using Baseball.Messaging.Producer;
using ErrorOr;

namespace StadiumService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// A typed publish path for one outbox event type. Owns the contract type, the topic,
/// and the partition-key selector. Receives the full <see cref="OutboxMessage"/> so it
/// can stamp the <c>KafkaEnvelope</c> with the row's <c>Id</c>, <c>EventType</c> and
/// <c>OccurredAt</c> verbatim — these MUST round-trip from the outbox to the wire.
/// </summary>
public interface IOutboxRoute
{
    Task<ErrorOr<Success>> PublishAsync(
        OutboxMessage message,
        IEventPublisher publisher,
        CancellationToken ct = default);
}
