using LeagueService.Domain.Enums;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.external-id-assigned")]
public record LeagueExternalIdAssigned(
    LeagueId LeagueId,
    LeagueExternalIdSource Source,
    string Value,
    DateTimeOffset OccurredAt) : IDomainEvent;
