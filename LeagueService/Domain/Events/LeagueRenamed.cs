using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.Events;

[OutboxEventType("league.renamed")]
public record LeagueRenamed(
    LeagueId LeagueId,
    string OldName,
    string NewName,
    DateTimeOffset OccurredAt) : IDomainEvent;
