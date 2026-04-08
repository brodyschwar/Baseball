using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Events;

[OutboxEventType("team.external-id-assigned")]
public record TeamExternalIdAssigned(
    TeamId TeamId,
    TeamExternalIdSource Source,
    string Value,
    DateTimeOffset OccurredAt) : IDomainEvent;
