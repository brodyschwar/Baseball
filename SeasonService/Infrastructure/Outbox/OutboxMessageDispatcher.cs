using Baseball.Messaging.Conventions;
using Baseball.Messaging.Envelope;
using Baseball.Messaging.Producer;
using ErrorOr;
using Microsoft.Extensions.Logging;
using SeasonService.Infrastructure.Abstractions.Outbox;

namespace SeasonService.Infrastructure.Outbox;

/// <summary>
/// Looks up the route for a message's event type and delegates to
/// <see cref="IOutboxRoute.PublishAsync"/> via the Kafka <see cref="IEventPublisher"/>.
///
/// Unroutable messages (no registered route) are dead-lettered to the producer-side DLQ
/// topic and marked processed so they do not block subsequent outbox rows. Transient
/// publish failures are propagated as errors so the poller retries on the next cycle.
/// </summary>
internal sealed class OutboxMessageDispatcher(
    IOutboxRouteRegistry _routeRegistry,
    IEventPublisher _publisher,
    ILogger<OutboxMessageDispatcher> _logger) : IOutboxMessageDispatcher
{
    private static readonly string DlqTopic =
        TopicNames.OutboxDlq.For(TopicNames.Ref.Seasons);

    public async Task<ErrorOr<Success>> DispatchAsync(OutboxMessage message, CancellationToken ct = default)
    {
        if (!_routeRegistry.TryGetRoute(message.EventType, out var route))
        {
            await DeadLetterAsync(
                message,
                reason: $"No outbox route registered for event type '{message.EventType}'.",
                ct);
            return Result.Success;
        }

        return await route.PublishAsync(message, _publisher, ct);
    }

    private async Task DeadLetterAsync(OutboxMessage message, string reason, CancellationToken ct)
    {
        _logger.LogError(
            "Dead-lettering outbox message {MessageId} (eventType={EventType}) to {DlqTopic}: {Reason}",
            message.Id,
            message.EventType,
            DlqTopic,
            reason);

        var deadLetter = new OutboxDeadLetter(
            OriginalMessageId:  message.Id,
            OriginalEventType:  message.EventType,
            OriginalPayload:    message.Payload,
            OriginalOccurredAt: message.OccurredAt,
            Reason:             reason,
            DeadLetteredAt:     DateTimeOffset.UtcNow);

        var envelope = new KafkaEnvelope<OutboxDeadLetter>
        {
            EventType     = "outbox.dead-letter",
            EventId       = message.Id,
            OccurredAt    = DateTimeOffset.UtcNow,
            SchemaVersion = 1,
            Payload       = deadLetter
        };

        try
        {
            await _publisher.PublishAsync(
                DlqTopic,
                partitionKey: message.Id.ToString("N"),
                envelope,
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Design note: if the DLQ publish fails we intentionally drop the event and absorb
            // the exception rather than rethrowing. Rethrowing would stall the outbox poller on
            // this message indefinitely, blocking all subsequent rows. Dropping and logging is the
            // standard at-least-once outbox tradeoff when both the primary topic and the DLQ are
            // unavailable simultaneously. Set up an alert on this log line in production so a
            // sustained DLQ failure is caught before significant data loss accumulates.
            _logger.LogError(
                ex,
                "Failed to dead-letter outbox message {MessageId} (eventType={EventType}) to {DlqTopic}. " +
                "Dropping the event to unblock the outbox. Original payload: {Payload}",
                message.Id,
                message.EventType,
                DlqTopic,
                message.Payload);
        }
    }
}
