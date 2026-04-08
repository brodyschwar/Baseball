using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Events;

/// <summary>
/// Raised when a franchise records an identity change (relocation or rebrand). Carries
/// both old and new identity fields so downstream consumers that maintain denormalized
/// state (e.g. read models caching team names) can update without a follow-up query.
/// </summary>
[OutboxEventType("team.identity-changed")]
public record TeamIdentityChanged(
    TeamId TeamId,
    string? OldCity,
    string OldNickname,
    string OldAbbreviation,
    string? NewCity,
    string NewNickname,
    string NewAbbreviation,
    DateOnly EffectiveFrom,
    IdentityChangeReason ChangeReason,
    DateTimeOffset OccurredAt) : IDomainEvent;
