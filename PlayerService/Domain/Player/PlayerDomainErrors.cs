using ErrorOr;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Player;

/// <summary>
/// Typed errors returned by <see cref="Player"/> aggregate methods. Mutating methods
/// return <see cref="ErrorOr{T}"/> instead of throwing <see cref="DomainException"/> so
/// expected business failures (conflict, not-found, validation) flow through the same
/// pipeline as application/persistence errors and reach the gRPC layer with the correct
/// status code mapping.
///
/// Constructor invariant violations still throw <see cref="DomainException"/> — those
/// are "should never happen" guards reachable only via a bug in the factory or the
/// rehydrator, not user input.
/// </summary>
public static class PlayerDomainErrors
{
    // ── Validation (input shape) ──────────────────────────────────────────────
    public static Error DateOfBirthInFuture =>
        Error.Validation("Player.DateOfBirthInFuture", "Player date of birth must be in the past.");

    public static Error DebutBeforeBirth =>
        Error.Validation("Player.DebutBeforeBirth", "Player debut date cannot be before date of birth.");

    public static Error HeightOutOfRange =>
        Error.Validation("Player.HeightOutOfRange", "Player height must be between 1 and 120 inches.");

    public static Error StatusBeforeBirth =>
        Error.Validation("Player.StatusBeforeBirth", "Player status cannot begin before date of birth.");

    public static Error StatusEffectiveInFuture =>
        Error.Validation("Player.StatusEffectiveInFuture", "Player status effective-from date cannot be in the future.");

    public static Error StatusEffectiveBeforeCurrentPeriod =>
        Error.Validation(
            "Player.StatusEffectiveBeforeCurrentPeriod",
            "Status change effective date cannot be before the current status period began.");

    public static Error InvalidStatusTransition(PlayerStatus from, PlayerStatus to) =>
        Error.Validation(
            "Player.InvalidStatusTransition",
            $"Cannot transition from {from} to {to}. {from} is a terminal status.");

    // ── Conflict ──────────────────────────────────────────────────────────────
    public static Error ExternalIdSourceTaken(PlayerExternalIdSource source) =>
        Error.Conflict(
            "Player.ExternalIdSourceTaken",
            $"Player already has an external id from source {source}. Remove it before assigning a new one.");

    public static Error CannotRemovePrimaryAlias =>
        Error.Conflict(
            "Player.CannotRemovePrimaryAlias",
            "Cannot remove the primary alias. Promote another alias first or rename the player.");

    // ── Not found (intra-aggregate) ───────────────────────────────────────────
    public static Error AliasNotFound(PlayerAliasId aliasId) =>
        Error.NotFound("Player.AliasNotFound", $"Alias {aliasId.Value} does not exist on this player.");

    public static Error StatusPeriodNotFound(PlayerStatusPeriodId periodId) =>
        Error.NotFound("Player.StatusPeriodNotFound",
            $"Status period {periodId.Value} does not exist on this player.");

    // ── Status period revision ─────────────────────────────────────────────
    public static Error InvalidStatusPeriodRange =>
        Error.Validation("Player.InvalidStatusPeriodRange",
            "effectiveTo must be strictly after effectiveFrom.");

    public static Error CannotRemoveOpenStatusPeriod =>
        Error.Conflict("Player.CannotRemoveOpenStatusPeriod",
            "Cannot remove the currently open status period. Transition to a different status first.");

    public static Error CannotRemoveOnlyStatusPeriod =>
        Error.Conflict("Player.CannotRemoveOnlyStatusPeriod",
            "Cannot remove the only status period on a player.");
}
