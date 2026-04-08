using TeamService.Domain.Enums;
using TeamService.Domain.Team;
using TeamService.Domain.ValueObjects;

namespace TeamServiceTests.Builders;

/// <summary>
/// Test data builders for the <see cref="Team"/> aggregate. All methods produce valid
/// aggregates with realistic historical data so that tests that rely on relative dates
/// (e.g. <c>effectiveFrom.AddDays(1)</c>) stay safely in the past.
/// </summary>
public static class TeamBuilder
{
    /// <summary>
    /// Returns a simple single-identity team (Boston Red Sox, founded 1901).
    /// </summary>
    public static Team RedSox(string? city = "Boston", string nickname = "Red Sox") =>
        Team.Register(city, nickname, "BOS", new DateOnly(1901, 4, 26)).Value;

    /// <summary>
    /// Returns the Montreal Expos as a single-identity team (before relocation).
    /// Useful for testing ChangeTeamIdentity and multi-period history scenarios.
    /// </summary>
    public static Team Expos() =>
        Team.Register("Montreal", "Expos", "MON", new DateOnly(1969, 4, 8)).Value;

    /// <summary>
    /// Returns a team that has undergone a relocation: the Montreal Expos became the
    /// Washington Nationals in 2005. Useful for testing multi-period identity history
    /// and alias preservation.
    /// </summary>
    public static Team ExposToNationals()
    {
        var team = Team.Register("Montreal", "Expos", "MON", new DateOnly(1969, 4, 8)).Value;
        team.ChangeIdentity(
            "Washington", "Nationals", "WSN",
            new DateOnly(2005, 4, 4),
            IdentityChangeReason.Relocation);
        team.ClearDomainEvents();
        return team;
    }

    /// <summary>
    /// Returns a team that has undergone a rebrand: the California Angels series of
    /// renames. Useful for testing multi-step identity changes in the same city.
    /// </summary>
    public static Team Angels()
    {
        var team = Team.Register("California", "Angels", "CAL", new DateOnly(1961, 4, 11)).Value;
        team.ChangeIdentity("Anaheim", "Angels", "ANA", new DateOnly(1997, 4, 1), IdentityChangeReason.Rebrand);
        team.ChangeIdentity("Los Angeles", "Angels of Anaheim", "LAA", new DateOnly(2005, 4, 5), IdentityChangeReason.Rebrand);
        team.ChangeIdentity("Los Angeles", "Angels", "LAA", new DateOnly(2016, 4, 4), IdentityChangeReason.Rebrand);
        team.ClearDomainEvents();
        return team;
    }

    /// <summary>
    /// Returns a team with a pre-seeded external ID (MlbStatsApi).
    /// </summary>
    public static Team WithExternalId(TeamExternalIdSource source = TeamExternalIdSource.MlbStatsApi, string value = "111")
    {
        var team = RedSox();
        team.AssignExternalId(new TeamExternalId(source, value));
        team.ClearDomainEvents();
        return team;
    }
}
