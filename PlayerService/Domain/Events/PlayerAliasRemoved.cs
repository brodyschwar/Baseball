using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

public record PlayerAliasRemoved(
    PlayerId PlayerId,
    PlayerAliasId AliasId,
    DateTimeOffset OccurredAt) : IDomainEvent;
