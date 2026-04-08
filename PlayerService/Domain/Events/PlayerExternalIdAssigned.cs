using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.external-id-assigned")]
public record PlayerExternalIdAssigned(
    PlayerId PlayerId,
    PlayerExternalIdSource Source,
    string Value,
    DateTimeOffset OccurredAt) : IDomainEvent;
