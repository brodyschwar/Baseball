using Baseball.Messaging.Conventions;
using Baseball.Messaging.Envelope;
using Baseball.Messaging.Producer;
using ErrorOr;
using LeagueService.Infrastructure.Abstractions.Outbox;
using Microsoft.Extensions.Logging;

namespace LeagueService.Infrastructure.Outbox;

/// <summary>
/// Looks up the route for a message's event type and delegates to
/// <see cref="IOutboxRoute.PublishAsync"/> via the Kafka <see cref="IEventPublisher"/>.
///
/// Failure semantics:
/// <list type="bullet">
///   <item><description><b>Unroutable</b> (no registered route for the event type) — the row
///   is republished verbatim to the DLQ topic for the leagues topic. The dispatch returns
///   success so the poller marks the original row processed; the DLQ topic becomes the
///   durable record.</description></item>
///   <item><description><b>Transient publish failure</b> — propagated as an
///   <see cref="ErrorOr"/> error so the poller leaves <c>processed_at</c> null and the row
///   is retried on the next cycle.</description></item>
/// </list>
/// </summary>
internal sealed class OutboxMessageDispatcher(
    IOutboxRouteRegistry _routeRegistry,
    IEventPublisher _publisher,
    ILogger<OutboxMessageDispatcher> _logger) : IOutboxMessageDispatcher
{
    private static readonly string DlqTopic = TopicNames.OutboxDlq.For(TopicNames.Ref.Leagues);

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
