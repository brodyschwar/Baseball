using System.Text.Json;
using Baseball.Messaging.Envelope;
using Baseball.Messaging.Producer;
using ErrorOr;
using SeasonService.Infrastructure.Abstractions.Outbox;

namespace SeasonService.Infrastructure.Outbox;

/// <summary>
/// Typed outbox route: deserialises the JSON payload to <typeparamref name="TEvent"/>,
/// computes the partition key, wraps the contract in a <see cref="KafkaEnvelope{T}"/>
/// stamped with the outbox row's identity, and publishes via <see cref="IEventPublisher"/>.
/// </summary>
internal sealed class OutboxRoute<TEvent>(
    string topic,
    Func<TEvent, string> partitionKeySelector) : IOutboxRoute
    where TEvent : class
{
    public async Task<ErrorOr<Success>> PublishAsync(
        OutboxMessage message,
        IEventPublisher publisher,
        CancellationToken ct = default)
    {
        TEvent? @event;
        try
        {
            @event = JsonSerializer.Deserialize<TEvent>(message.Payload);
        }
        catch (JsonException ex)
        {
            return Error.Failure(
                "OutboxRoute.PublishAsync",
                $"Payload for {typeof(TEvent).Name} is not valid JSON: {ex.Message}");
        }

        if (@event is null)
            return Error.Failure(
                "OutboxRoute.PublishAsync",
                $"Deserialised payload for {typeof(TEvent).Name} was null");

        var envelope = new KafkaEnvelope<TEvent>
        {
            EventType     = message.EventType,
            EventId       = message.Id,
            OccurredAt    = message.OccurredAt,
            SchemaVersion = 1,
            Payload       = @event
        };

        try
        {
            var partitionKey = partitionKeySelector(@event);
            await publisher.PublishAsync(topic, partitionKey, envelope, ct);
            return Result.Success;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Error.Failure(
                "OutboxRoute.PublishAsync",
                $"Failed to publish {typeof(TEvent).Name} to topic '{topic}': {ex.Message}");
        }
    }
}
