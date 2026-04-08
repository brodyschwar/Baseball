using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

public record PlayerAliasAdded(
    PlayerId PlayerId,
    PlayerAliasId AliasId,
    string Value,
    string? Source,
    DateTimeOffset OccurredAt) : IDomainEvent;
