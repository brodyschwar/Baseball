using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.status-period-inserted")]
public record PlayerStatusPeriodInserted(
    PlayerId PlayerId,
    PlayerStatus Status,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    DateTimeOffset OccurredAt) : IDomainEvent;
