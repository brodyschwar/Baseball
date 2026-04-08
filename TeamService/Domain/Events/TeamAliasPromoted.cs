using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Events;

[OutboxEventType("team.alias-promoted")]
public record TeamAliasPromoted(
    TeamId TeamId,
    TeamAliasId PromotedAliasId,
    TeamAliasId DemotedAliasId,
    DateTimeOffset OccurredAt) : IDomainEvent;
