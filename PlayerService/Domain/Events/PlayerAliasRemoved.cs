using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.alias-removed")]
public record PlayerAliasRemoved(
    PlayerId PlayerId,
    PlayerAliasId AliasId,
    DateTimeOffset OccurredAt) : IDomainEvent;
