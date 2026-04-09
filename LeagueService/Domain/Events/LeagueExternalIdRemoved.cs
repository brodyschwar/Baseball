using LeagueService.Domain.Enums;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.external-id-removed")]
public record LeagueExternalIdRemoved(
    LeagueId LeagueId,
    LeagueExternalIdSource Source,
    DateTimeOffset OccurredAt) : IDomainEvent;
