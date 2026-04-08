using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.external-id-removed")]
public record PlayerExternalIdRemoved(
    PlayerId PlayerId,
    PlayerExternalIdSource Source,
    string Value,
    DateTimeOffset OccurredAt) : IDomainEvent;
