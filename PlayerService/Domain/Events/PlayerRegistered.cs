using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

/// <summary>
/// Raised when a brand-new player is registered. Carries the full initial snapshot
/// so the integration event published downstream can stand alone without a follow-up
/// read on the producer.
/// </summary>
[OutboxEventType("player.registered")]
public record PlayerRegistered(
    PlayerId PlayerId,
    FullName Name,
    DateOnly DateOfBirth,
    BirthCity BirthCity,
    int? HeightInches,
    BattingHandedness BattingHandedness,
    ThrowingHandedness ThrowingHandedness,
    DateOnly? DebutDate,
    IReadOnlyList<PlayerExternalId> InitialExternalIds,
    DateTimeOffset OccurredAt) : IDomainEvent;
