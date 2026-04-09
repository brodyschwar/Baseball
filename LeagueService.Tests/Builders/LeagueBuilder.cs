using LeagueService.Domain.League;
using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Builders;

/// <summary>
/// Test-only factory for <see cref="League"/> aggregates. Produces valid-by-default
/// instances so individual tests only need to specify the fields they care about.
/// </summary>
public static class LeagueBuilder
{
    /// <summary>Returns a freshly registered MLB league with no structures.</summary>
    public static League Mlb() =>
        League.Register("Major League Baseball", "MLB").Value;

    /// <summary>Returns a freshly registered NPB league with no structures.</summary>
    public static League Npb() =>
        League.Register("Nippon Professional Baseball", "NPB").Value;

    /// <summary>
    /// Returns an MLB league with one active league structure (effective 1969-01-01).
    /// Domain events are cleared before returning.
    /// </summary>
    public static (League League, LeagueStructureId StructureId) MlbWithStructure()
    {
        var league = Mlb();
        league.ClearDomainEvents();
        var structureId = league.AddLeagueStructure(new DateOnly(1969, 1, 1)).Value;
        league.ClearDomainEvents();
        return (league, structureId);
    }

    /// <summary>
    /// Returns an MLB league with one active structure containing AL and NL conferences,
    /// each with one division. Domain events are cleared before returning.
    /// </summary>
    public static (League League, LeagueStructureId StructureId,
                   ConferenceId AlId, ConferenceId NlId,
                   DivisionId AlEastId, DivisionId NlEastId)
        MlbWithConferencesAndDivisions()
    {
        var league = Mlb();
        league.ClearDomainEvents();

        var structureId = league.AddLeagueStructure(new DateOnly(1969, 1, 1)).Value;
        var alId = league.AddConference(structureId, "American League").Value;
        var nlId = league.AddConference(structureId, "National League").Value;
        var alEastId = league.AddDivision(structureId, alId, "AL East").Value;
        var nlEastId = league.AddDivision(structureId, nlId, "NL East").Value;
        league.ClearDomainEvents();

        return (league, structureId, alId, nlId, alEastId, nlEastId);
    }
}
