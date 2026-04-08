using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Events;

[OutboxEventType("team.external-id-removed")]
public record TeamExternalIdRemoved(
    TeamId TeamId,
    TeamExternalIdSource Source,
    string Value,
    DateTimeOffset OccurredAt) : IDomainEvent;
