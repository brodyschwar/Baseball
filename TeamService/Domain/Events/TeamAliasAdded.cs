using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Events;

[OutboxEventType("team.alias-added")]
public record TeamAliasAdded(
    TeamId TeamId,
    TeamAliasId AliasId,
    string Value,
    string NormalizedValue,
    string? Source,
    bool IsPrimary,
    DateTimeOffset OccurredAt) : IDomainEvent;
