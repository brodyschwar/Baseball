using ErrorOr;
using LeagueService.Domain.Enums;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.League;

/// <summary>
/// Typed errors returned by <see cref="League"/> aggregate methods. Mutating methods
/// return <see cref="ErrorOr{T}"/> instead of throwing <see cref="DomainException"/> so
/// expected business failures (conflict, not-found, validation) flow through the same
/// pipeline as application/persistence errors and reach the gRPC layer with the correct
/// status code mapping.
///
/// Constructor invariant violations still throw <see cref="DomainException"/> — those
/// are "should never happen" guards reachable only via a bug in the factory or the
/// rehydrator, not user input.
/// </summary>
public static class LeagueDomainErrors
{
    // ── Validation (input shape) ──────────────────────────────────────────────
    public static Error NameRequired =>
        Error.Validation("League.NameRequired", "League name must not be empty.");

    public static Error NameTooLong =>
        Error.Validation("League.NameTooLong",
            $"League name must not exceed {League.MaxNameLength} characters.");

    public static Error AbbreviationRequired =>
        Error.Validation("League.AbbreviationRequired", "League abbreviation must not be empty.");

    public static Error AbbreviationTooLong =>
        Error.Validation("League.AbbreviationTooLong",
            $"League abbreviation must not exceed {League.MaxAbbreviationLength} characters.");

    public static Error ConferenceNameRequired =>
        Error.Validation("League.ConferenceNameRequired", "Conference name must not be empty.");

    public static Error ConferenceNameTooLong =>
        Error.Validation("League.ConferenceNameTooLong",
            $"Conference name must not exceed {League.MaxChildNameLength} characters.");

    public static Error DivisionNameRequired =>
        Error.Validation("League.DivisionNameRequired", "Division name must not be empty.");

    public static Error DivisionNameTooLong =>
        Error.Validation("League.DivisionNameTooLong",
            $"Division name must not exceed {League.MaxChildNameLength} characters.");

    public static Error StructureDeactivatedBeforeStart =>
        Error.Validation("League.StructureDeactivatedBeforeStart",
            "Structure deactivation date must be after its activation date.");

    public static Error ExternalIdValueRequired =>
        Error.Validation("League.ExternalIdValueRequired", "External id value must not be empty.");

    // ── Not Found ─────────────────────────────────────────────────────────────
    public static Error StructureNotFound(LeagueStructureId id) =>
        Error.NotFound("League.StructureNotFound",
            $"League structure {id.Value} does not exist in this league.");

    public static Error ConferenceNotFound(ConferenceId id) =>
        Error.NotFound("League.ConferenceNotFound",
            $"Conference {id.Value} does not exist in this league.");

    public static Error DivisionNotFound(DivisionId id) =>
        Error.NotFound("League.DivisionNotFound",
            $"Division {id.Value} does not exist in this league.");

    public static Error ExternalIdNotFound(LeagueExternalIdSource source) =>
        Error.NotFound("League.ExternalIdNotFound",
            $"No external id from source {source} is assigned to this league.");

    // ── Conflict ──────────────────────────────────────────────────────────────
    public static Error OpenStructureAlreadyExists =>
        Error.Conflict("League.OpenStructureAlreadyExists",
            "This league already has an active structure. Deactivate it before adding a new one.");

    public static Error StructureAlreadyDeactivated(LeagueStructureId id) =>
        Error.Conflict("League.StructureAlreadyDeactivated",
            $"League structure {id.Value} has already been deactivated.");

    public static Error ConferenceNameDuplicate(string name) =>
        Error.Conflict("League.ConferenceNameDuplicate",
            $"A conference named '{name}' already exists in this structure.");

    public static Error DivisionNameDuplicate(string name) =>
        Error.Conflict("League.DivisionNameDuplicate",
            $"A division named '{name}' already exists in this conference.");

    public static Error StructureNotActive(LeagueStructureId id) =>
        Error.Conflict("League.StructureNotActive",
            $"League structure {id.Value} is deactivated. Conferences and divisions can only be added to active structures.");

    public static Error ExternalIdSourceTaken(LeagueExternalIdSource source) =>
        Error.Conflict("League.ExternalIdSourceTaken",
            $"This league already has an external id from source {source}. Remove it before assigning a new one.");

    public static Error AbbreviationConflict(string abbreviation) =>
        Error.Conflict("League.AbbreviationConflict",
            $"A league with abbreviation '{abbreviation}' already exists.");

    public static Error ExternalIdConflict(LeagueExternalIdSource source, string value) =>
        Error.Conflict("League.ExternalIdConflict",
            $"External id '{value}' from source {source} is already assigned to another league.");
}
