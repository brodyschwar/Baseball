using Baseball.Messaging.Conventions;
using Baseball.Messaging.Envelope;
using Baseball.Messaging.Producer;
using ErrorOr;
using Microsoft.Extensions.Logging;
using PlayerService.Infrastructure.Abstractions.Outbox;

namespace PlayerService.Infrastructure.Outbox;

/// <summary>
/// Looks up the route for a message's event type and delegates to
/// <see cref="IOutboxRoute.PublishAsync"/> via the Kafka <see cref="IEventPublisher"/>.
///
/// Failure semantics:
/// <list type="bullet">
///   <item><description><b>Unroutable</b> (no registered route for the event type) — the row
///   is republished verbatim to the producer-side DLQ topic
///   (<see cref="TopicNames.OutboxDlq.Players"/>) wrapped in an
///   <see cref="OutboxDeadLetter"/>. The dispatch returns success so the poller can mark
///   the original row processed; the DLQ topic becomes the durable record. Unroutable rows
///   are permanent failures (a developer must add a route) — retrying forever would block
///   every other event in the outbox behind a poison message.</description></item>
///   <item><description><b>Transient publish failure</b> (broker unavailable, serialization
///   exception, etc.) — propagated as an <see cref="ErrorOr"/> error so the poller leaves
///   <c>processed_at</c> null and the row is retried on the next cycle.</description></item>
/// </list>
/// </summary>
internal sealed class OutboxMessageDispatcher(
    IOutboxRouteRegistry _routeRegistry,
    IEventPublisher _publisher,
    ILogger<OutboxMessageDispatcher> _logger) : IOutboxMessageDispatcher
{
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
            TopicNames.OutboxDlq.Players,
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
                TopicNames.OutboxDlq.Players,
                partitionKey: message.Id.ToString("N"),
                envelope,
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The DLQ publish itself failed (broker down, serialization error, etc.).
            // The originating failure is permanent (no route registered) so retrying it
            // forever would block every other event behind a poison message. Drop the
            // event: log loudly and let the caller mark the row processed. Operators
            // need the log to recover the lost payload from the source row.
            _logger.LogError(
                ex,
                "Failed to dead-letter outbox message {MessageId} (eventType={EventType}) to {DlqTopic}. " +
                "Dropping the event to unblock the outbox. Original payload: {Payload}",
                message.Id,
                message.EventType,
                TopicNames.OutboxDlq.Players,
                message.Payload);
        }
    }
}
