using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.status-changed")]
public record PlayerStatusChanged(
    PlayerId PlayerId,
    PlayerStatus PreviousStatus,
    PlayerStatus NewStatus,
    DateOnly EffectiveFrom,
    DateTimeOffset OccurredAt) : IDomainEvent;
