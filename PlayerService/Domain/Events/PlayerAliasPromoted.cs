using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.alias-promoted")]
public record PlayerAliasPromoted(
    PlayerId PlayerId,
    PlayerAliasId PromotedAliasId,
    PlayerAliasId DemotedAliasId,
    DateTimeOffset OccurredAt) : IDomainEvent;
