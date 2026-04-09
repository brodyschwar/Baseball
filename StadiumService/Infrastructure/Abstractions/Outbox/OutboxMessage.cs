namespace StadiumService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Lightweight read model for a pending outbox row. Used by the polling publisher
/// to dispatch domain events to Kafka topics.
/// </summary>
public sealed record OutboxMessage(
    Guid Id,
    string EventType,
    string Payload,
    DateTimeOffset OccurredAt);
