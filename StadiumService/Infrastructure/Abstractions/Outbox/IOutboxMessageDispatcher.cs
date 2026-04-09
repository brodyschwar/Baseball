using ErrorOr;

namespace StadiumService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Resolves the route for a pending outbox message and publishes it via Kafka.
/// </summary>
public interface IOutboxMessageDispatcher
{
    Task<ErrorOr<Success>> DispatchAsync(OutboxMessage message, CancellationToken ct = default);
}
