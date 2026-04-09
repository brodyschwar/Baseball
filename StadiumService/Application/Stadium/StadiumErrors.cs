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

    public static Error ExternalIdConflict(IReadOnlyList<StadiumExternalId> candidates) =>
        Error.Conflict(
            "Stadium.ExternalIdConflict",
            candidates.Count == 1
                ? $"External id ({candidates[0].Source}, '{candidates[0].Value}') is already assigned to another stadium."
                : $"One of the following external ids is already assigned to another stadium: {string.Join(", ", candidates.Select(c => $"({c.Source}, '{c.Value}')"))}");
}
