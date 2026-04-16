using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.status-period-removed")]
public record PlayerStatusPeriodRemoved(
    PlayerId PlayerId,
    PlayerStatusPeriodId RemovedPeriodId,
    PlayerStatus RemovedStatus,
    PlayerStatusPeriodId AbsorbingPeriodId,
    DateOnly AbsorbingEffectiveFrom,
    DateOnly? AbsorbingEffectiveTo,
    DateTimeOffset OccurredAt) : IDomainEvent;
