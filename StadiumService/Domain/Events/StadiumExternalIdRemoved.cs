using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Events;

/// <summary>
/// Raised when an external id is removed from a stadium. Includes
/// <see cref="RemovedValue"/> so consumers can invalidate caches keyed by that
/// external id without a second lookup.
/// </summary>
[OutboxEventType("stadium.external-id-removed")]
public record StadiumExternalIdRemoved(
    StadiumId StadiumId,
    StadiumExternalIdSource Source,
    string RemovedValue,
    DateTimeOffset OccurredAt) : IDomainEvent;
