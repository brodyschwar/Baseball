using ErrorOr;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Team;

/// <summary>
/// Centralized factory for the typed errors returned by Team command/query handlers.
/// Handlers never throw for expected failures — they return one of these via ErrorOr.
/// </summary>
public static class TeamErrors
{
    public static Error NotFound(TeamId id) =>
        Error.NotFound("Team.NotFound", $"No team found with id '{id.Value}'.");

    public static Error ExternalIdConflict(IEnumerable<TeamExternalId> ids)
    {
        var sources = string.Join(", ", ids.Select(e => e.Source));
        return Error.Conflict(
            "Team.ExternalIdConflict",
            $"One or more external ids ({sources}) are already assigned to another team.");
    }
}
