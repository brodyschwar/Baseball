using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.alias-added")]
public record PlayerAliasAdded(
    PlayerId PlayerId,
    PlayerAliasId AliasId,
    string Value,
    string NormalizedValue,
    string? Source,
    bool IsPrimary,
    DateTimeOffset OccurredAt) : IDomainEvent;
