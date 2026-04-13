using ErrorOr;
using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Team;

/// <summary>
/// Typed errors returned by <see cref="Team"/> aggregate methods. Mutating methods
/// return <see cref="ErrorOr{T}"/> instead of throwing <see cref="DomainException"/> so
/// expected business failures (conflict, not-found, validation) flow through the same
/// pipeline as application/persistence errors and reach the gRPC layer with the correct
/// status code mapping.
///
/// Constructor invariant violations still throw <see cref="DomainException"/> — those
/// are "should never happen" guards reachable only via a bug in the factory or the
/// rehydrator, not user input.
/// </summary>
public static class TeamDomainErrors
{
    // ── Validation (input shape) ──────────────────────────────────────────────
    public static Error IdentityChangeEffectiveTooEarly =>
        Error.Validation(
            "Team.IdentityChangeEffectiveTooEarly",
            "Identity change effective date cannot be before the current identity period began.");

    // ── Conflict ──────────────────────────────────────────────────────────────
    public static Error ExternalIdSourceTaken(Enums.TeamExternalIdSource source) =>
        Error.Conflict(
            "Team.ExternalIdSourceTaken",
            $"Team already has an external id from source {source}. Remove it before assigning a new one.");

    public static Error CannotRemovePrimaryAlias =>
        Error.Conflict(
            "Team.CannotRemovePrimaryAlias",
            "Cannot remove the primary alias. Promote another alias first or change the team identity.");

    public static Error AliasMismatchesCurrentIdentity =>
        Error.Validation(
            "Team.AliasMismatchesCurrentIdentity",
            "The alias being promoted does not match the current identity's full name. " +
            "Use ChangeTeamIdentity to change the canonical name, then promote the new primary alias.");

    // ── Not found (intra-aggregate) ───────────────────────────────────────────
    public static Error AliasNotFound(TeamAliasId aliasId) =>
        Error.NotFound("Team.AliasNotFound", $"Alias {aliasId.Value} does not exist on this team.");

    // ── Unexpected (data-integrity guard) ────────────────────────────────────
    public static Error PrimaryAliasInvariantViolated =>
        Error.Unexpected(
            "Team.PrimaryAliasInvariantViolated",
            "Exactly one primary alias expected. This indicates a data integrity issue — " +
            "the aggregate was rehydrated into an invalid state.");
}
