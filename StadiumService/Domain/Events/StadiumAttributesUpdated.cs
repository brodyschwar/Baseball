using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Events;

/// <summary>
/// Raised when any mutable attribute of a stadium changes. Carries both old and new
/// values for all mutable fields so downstream read models can determine cheaply which
/// attributes actually changed (e.g. ignore pure name changes for park-factor purposes).
/// For unchanged fields, the old and new values will be equal.
/// </summary>
[OutboxEventType("stadium.attributes-updated")]
public record StadiumAttributesUpdated(
    StadiumId StadiumId,
    string OldName,
    string NewName,
    PlayingSurfaceType OldPlayingSurface,
    PlayingSurfaceType NewPlayingSurface,
    int? OldCapacity,
    int? NewCapacity,
    FieldDimensions? OldDimensions,
    FieldDimensions? NewDimensions,
    DateTimeOffset OccurredAt) : IDomainEvent;
