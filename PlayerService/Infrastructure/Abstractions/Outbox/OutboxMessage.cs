namespace PlayerService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Lightweight read model for a pending outbox row. Carries everything the
/// publisher pipeline needs to construct a <c>KafkaEnvelope</c> without
/// re-loading the EF entity.
/// </summary>
public sealed record OutboxMessage(
    Guid Id,
    string EventType,
    string Payload,
    DateTimeOffset OccurredAt);
