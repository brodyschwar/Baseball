using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Events;

/// <summary>
/// Raised when a new attribute period opens on a stadium — either at registration
/// (initial period) or when <see cref="Stadium.Stadium.RecordAttributeChange"/> is called.
/// Carries the complete attribute snapshot for the new period so downstream read models
/// can maintain point-in-time park-factor history without additional lookups.
/// </summary>
[OutboxEventType("stadium.attributes-period-opened")]
public record StadiumAttributesPeriodOpened(
    StadiumId                 StadiumId,
    StadiumAttributesPeriodId PeriodId,
    DateOnly                  EffectiveFrom,
    /// <summary>The EffectiveTo that was set on the previous period when this one opened; null for the very first period.</summary>
    DateOnly?                 PreviousPeriodClosedAt,
    PlayingSurfaceType        PlayingSurface,
    RoofType                  RoofType,
    int?                      Capacity,
    FieldDimensions?          Dimensions,
    DateTimeOffset            OccurredAt) : IDomainEvent;
