using ErrorOr;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Season;

/// <summary>
/// Typed errors returned by <see cref="Season"/> aggregate methods. Mutating methods
/// return <see cref="ErrorOr{T}"/> instead of throwing <see cref="DomainException"/>
/// so expected business failures flow through the same pipeline as application and
/// persistence errors and reach the gRPC layer with the correct status code mapping.
/// </summary>
public static class SeasonDomainErrors
{
    public static Error YearTooEarly =>
        Error.Validation("Season.YearTooEarly", "Season year must be 1800 or later.");

    public static Error TeamAlreadyInSeason(TeamId teamId) =>
        Error.Conflict(
            "Season.TeamAlreadyInSeason",
            $"Team {teamId.Value} is already a participant in this season.");

    public static Error TeamNotInSeason(TeamId teamId) =>
        Error.NotFound(
            "Season.TeamNotInSeason",
            $"Team {teamId.Value} is not a participant in this season.");
}
