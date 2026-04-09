using ErrorOr;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Stadium;

/// <summary>
/// Centralized factory for the typed errors returned by Stadium command/query handlers.
/// Handlers never throw for expected failures — they return one of these via ErrorOr.
/// </summary>
public static class StadiumErrors
{
    public static Error NotFound(StadiumId id) =>
        Error.NotFound("Stadium.NotFound", $"No stadium found with id '{id.Value}'.");

    /// <summary>
    /// Surfaced when a unique-index violation on <c>(source, value)</c> is detected at commit
    /// time — the supplied external id is already assigned to a different stadium.
    /// </summary>
    public static Error ExternalIdConflict(StadiumExternalIdSource source, string value) =>
        Error.Conflict(
            "Stadium.ExternalIdConflict",
            $"External id ({source}, '{value}') is already assigned to another stadium.");
}
