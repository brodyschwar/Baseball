using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Events;

/// <summary>
/// Raised when a stadium is permanently closed. Includes <see cref="OpenedOn"/> so
/// consumers can compute the operational lifespan without a second lookup.
/// </summary>
[OutboxEventType("stadium.closed")]
public record StadiumClosed(
    StadiumId StadiumId,
    DateOnly ClosedOn,
    DateOnly OpenedOn,
    DateTimeOffset OccurredAt) : IDomainEvent;
