using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Events;

[OutboxEventType("team.alias-removed")]
public record TeamAliasRemoved(
    TeamId TeamId,
    TeamAliasId AliasId,
    DateTimeOffset OccurredAt) : IDomainEvent;
