using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

public record PlayerAliasPromoted(
    PlayerId PlayerId,
    PlayerAliasId AliasId,
    DateTimeOffset OccurredAt) : IDomainEvent;
