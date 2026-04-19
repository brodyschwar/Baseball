using ErrorOr;
using StadiumService.Domain.Enums;

namespace StadiumService.Domain.Stadium;

/// <summary>
/// Typed errors returned by <see cref="Stadium"/> aggregate methods.
/// Constructor invariant violations still throw <see cref="DomainException"/> — those
/// are reachable only via a bug in the factory or rehydrator, not via user input.
/// </summary>
public static class StadiumDomainErrors
{
    // ── Validation ────────────────────────────────────────────────────────────
    public static Error NameCannotBeEmpty =>
        Error.Validation("Stadium.NameCannotBeEmpty", "Stadium name must not be empty.");

    public static Error NameTooLong =>
        Error.Validation("Stadium.NameTooLong", "Stadium name must not exceed 200 characters.");

    public static Error ElevationOutOfRange =>
        Error.Validation("Stadium.ElevationOutOfRange",
            "Stadium elevation must be between -1400 and 15000 feet above sea level.");

    public static Error CapacityMustBePositive =>
        Error.Validation("Stadium.CapacityMustBePositive", "Stadium capacity must be a positive value.");

    public static Error InvalidDimensions =>
        Error.Validation("Stadium.InvalidDimensions",
            "Stadium dimensions are invalid: LeftField, Center, and RightField must be positive.");

    public static Error ClosingDateNotAfterOpeningDate =>
        Error.Validation("Stadium.ClosingDateNotAfterOpeningDate",
            "Stadium closing date must be strictly after the opening date.");

    // ── Conflict ──────────────────────────────────────────────────────────────
    public static Error AlreadyClosed =>
        Error.Conflict("Stadium.AlreadyClosed", "Stadium is already closed and cannot be closed again.");

    public static Error ExternalIdSourceAlreadyAssigned(StadiumExternalIdSource source) =>
        Error.Conflict(
            "Stadium.ExternalIdSourceAlreadyAssigned",
            $"Stadium already has an external id from source {source}. Remove it before assigning a new one.");

    // ── Not found (intra-aggregate) ───────────────────────────────────────────
    public static Error ExternalIdSourceNotFound(StadiumExternalIdSource source) =>
        Error.NotFound(
            "Stadium.ExternalIdSourceNotFound",
            $"No external id from source {source} is assigned to this stadium.");

    // ── Attribute period ──────────────────────────────────────────────────────
    public static Error AttributePeriodsCannotBeEmpty =>
        Error.Validation("Stadium.AttributePeriodsCannotBeEmpty",
            "At least one attribute period must be provided when registering a stadium.");

    public static Error FirstPeriodMustStartOnOpeningDate =>
        Error.Validation("Stadium.FirstPeriodMustStartOnOpeningDate",
            "The first attribute period's effective-from date must equal the stadium's opening date.");

    public static Error AttributePeriodsMustBeStrictlyAscending =>
        Error.Validation("Stadium.AttributePeriodsMustBeStrictlyAscending",
            "Attribute periods must be ordered by effective-from ascending with no duplicate dates.");

    public static Error AttributePeriodEffectiveDateTooEarly =>
        Error.Validation(
            "Stadium.AttributePeriodEffectiveDateTooEarly",
            "The effective date for the new attribute period must be strictly after the current open period's effective-from date.");

    public static Error AttributePeriodEffectiveDateBeforeOpen =>
        Error.Validation(
            "Stadium.AttributePeriodEffectiveDateBeforeOpen",
            "The effective date for the new attribute period must not be before the stadium's opening date.");

    public static Error AttributePeriodEffectiveDateAfterClose =>
        Error.Validation(
            "Stadium.AttributePeriodEffectiveDateAfterClose",
            "The effective date for the new attribute period must be strictly before the stadium's closing date.");
}
