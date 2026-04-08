using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Events;

/// <summary>
/// Raised when a brand-new franchise is registered. Carries the full founding identity
/// snapshot so the integration event published downstream can stand alone without a
/// follow-up read on the producer.
/// </summary>
[OutboxEventType("team.registered")]
public record TeamRegistered(
    TeamId TeamId,
    string? City,
    string Nickname,
    string Abbreviation,
    DateOnly EffectiveFrom,
    IReadOnlyList<TeamExternalId> InitialExternalIds,
    DateTimeOffset OccurredAt) : IDomainEvent;
