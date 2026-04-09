using SeasonService.Domain.Season;
using SeasonService.Domain.ValueObjects;

namespace SeasonServiceTests.Builders;

public static class SeasonBuilder
{
    public static readonly LeagueId DefaultLeagueId =
        LeagueId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    public static readonly TeamId DefaultHomeTeamId =
        TeamId.From(Guid.Parse("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA"));

    public static readonly TeamId DefaultAwayTeamId =
        TeamId.From(Guid.Parse("BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBBB"));

    public static readonly DivisionId DefaultDivisionId =
        DivisionId.From(Guid.Parse("CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCCC"));

    public static readonly ConferenceId DefaultConferenceId =
        ConferenceId.From(Guid.Parse("DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDDD"));

    /// <summary>Creates a valid empty season (no teams enrolled).</summary>
    public static Season Empty(int year = 2024) =>
        Season.Create(DefaultLeagueId, year).Value;

    /// <summary>Creates a season with two teams already enrolled and events cleared.</summary>
    public static Season WithTwoTeams(int year = 2024)
    {
        var season = Season.Create(DefaultLeagueId, year).Value;

        var awayDivisionId = DivisionId.From(Guid.Parse("EEEEEEEE-EEEE-EEEE-EEEE-EEEEEEEEEEEE"));
        var awayConferenceId = ConferenceId.From(Guid.Parse("FFFFFFFF-FFFF-FFFF-FFFF-FFFFFFFFFFFF"));

        season.AddTeam(DefaultHomeTeamId, DefaultDivisionId, DefaultConferenceId);
        season.AddTeam(DefaultAwayTeamId, awayDivisionId, awayConferenceId);
        season.ClearDomainEvents();
        return season;
    }
}
