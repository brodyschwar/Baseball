using ErrorOr;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Player;

/// <summary>
/// Centralized factory for the typed errors returned by Player command/query handlers.
/// Handlers never throw for expected failures — they return one of these via ErrorOr.
/// </summary>
public static class PlayerErrors
{
    public static Error NotFound(PlayerId id) =>
        Error.NotFound("Player.NotFound", $"No player found with id '{id.Value}'.");

    public static Error ExternalIdConflict(PlayerExternalIdSource source, string value, PlayerId owner) =>
        Error.Conflict(
            "Player.ExternalIdConflict",
            $"External id ({source}, {value}) is already assigned to player '{owner.Value}'.");

    /// <summary>
    /// Surfaced when a unique-index violation on <c>(source, value)</c> is detected at commit
    /// time. We do not know which of the candidate ids collided (the database only tells us
    /// the constraint), so the description enumerates the candidates instead.
    /// </summary>
    public static Error ExternalIdConflict(IEnumerable<PlayerExternalId> candidates) =>
        Error.Conflict(
            "Player.ExternalIdConflict",
            "One or more of the supplied external ids is already assigned to another player: " +
            string.Join(", ", candidates.Select(c => $"({c.Source}, {c.Value})")));
}
