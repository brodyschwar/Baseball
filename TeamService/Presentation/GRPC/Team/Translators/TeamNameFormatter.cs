namespace TeamService.Presentation.GRPC.Team.Translators;

/// <summary>
/// Produces the canonical display name for a team from its city and nickname components.
/// </summary>
internal static class TeamNameFormatter
{
    /// <summary>
    /// Returns <c>"{city} {nickname}"</c> when <paramref name="city"/> is non-empty,
    /// or just <c>"{nickname}"</c> when the team has no city prefix.
    /// </summary>
    public static string GetFullName(string? city, string nickname) =>
        string.IsNullOrEmpty(city) ? nickname : $"{city} {nickname}";
}
