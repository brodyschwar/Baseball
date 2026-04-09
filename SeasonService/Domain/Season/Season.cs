using ErrorOr;
using SeasonService.Domain.Events;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Season;

/// <summary>
/// Aggregate root that binds together a league, a calendar year, and the set of teams
/// participating in that season. It owns team alignment (which team plays in which
/// division/conference) but does NOT own the game schedule — <c>ScheduledGame</c> is
/// a separate aggregate root to avoid loading thousands of game records when all that
/// is needed is a team-alignment query.
/// </summary>
public class Season : AggregateRoot<SeasonId>
{
    public const int MinYear = 1800;

    private readonly List<TeamSeason> _teamSeasons;

    private Season(SeasonId id, IEnumerable<TeamSeason> teamSeasons)
        : base(id)
    {
        LeagueId = id.LeagueId;
        Year = id.Year;
        _teamSeasons = teamSeasons.ToList();
    }

    // ── Properties ────────────────────────────────────────────────────────────

    /// <summary>Foreign reference to the league this season belongs to.</summary>
    public LeagueId LeagueId { get; }

    /// <summary>Calendar year of the season.</summary>
    public int Year { get; }

    public IReadOnlyList<TeamSeason> TeamSeasons => _teamSeasons.AsReadOnly();

    // ── Factories ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a brand-new empty season for the given league and year. Raises
    /// <see cref="SeasonCreated"/>.
    /// </summary>
    public static ErrorOr<Season> Create(
        LeagueId leagueId,
        int year,
        TimeProvider? timeProvider = null)
    {
        if (year < MinYear)
            return SeasonDomainErrors.YearTooEarly;

        var id = new SeasonId(leagueId, year);
        var season = new Season(id, []);
        season.Raise(new SeasonCreated(id, leagueId, year,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return season;
    }

    /// <summary>
    /// Reconstructs a <see cref="Season"/> from persisted state. Does not raise any
    /// domain events. Used by Infrastructure rehydrators; do not call from Application
    /// or Presentation code.
    /// </summary>
    public static Season Rehydrate(SeasonId id, IEnumerable<TeamSeason> teamSeasons)
    {
        var season = new Season(id, teamSeasons);
        season.ClearDomainEvents();
        return season;
    }

    // ── Behaviour Methods ─────────────────────────────────────────────────────

    /// <summary>
    /// Enrolls a team in this season, recording its division and conference assignment.
    /// Raises <see cref="TeamAddedToSeason"/>.
    /// </summary>
    public ErrorOr<Success> AddTeam(
        TeamId teamId,
        DivisionId divisionId,
        ConferenceId conferenceId,
        TimeProvider? timeProvider = null)
    {
        if (ContainsTeam(teamId))
            return SeasonDomainErrors.TeamAlreadyInSeason(teamId);

        var teamSeasonId = new TeamSeasonId(teamId, Id);
        var teamSeason = new TeamSeason(teamSeasonId, divisionId, conferenceId);
        _teamSeasons.Add(teamSeason);

        Raise(new TeamAddedToSeason(Id, teamId, divisionId, conferenceId,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Removes a team from this season. Does not check for scheduled games — that guard
    /// lives in the <c>RemoveTeamFromSeason</c> command handler via
    /// <c>IScheduledGameRepository.AnyGamesForTeamInSeasonAsync</c>. Raises
    /// <see cref="TeamRemovedFromSeason"/>.
    /// </summary>
    public ErrorOr<Success> RemoveTeam(TeamId teamId, TimeProvider? timeProvider = null)
    {
        var teamSeason = _teamSeasons.FirstOrDefault(ts => ts.TeamId == teamId);
        if (teamSeason is null)
            return SeasonDomainErrors.TeamNotInSeason(teamId);

        _teamSeasons.Remove(teamSeason);
        Raise(new TeamRemovedFromSeason(Id, teamId,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>Returns true if the given team is enrolled in this season.</summary>
    public bool ContainsTeam(TeamId teamId) =>
        _teamSeasons.Any(ts => ts.TeamId == teamId);

    /// <summary>Returns the <see cref="TeamSeason"/> for the given team, or null if not enrolled.</summary>
    public TeamSeason? FindTeamSeason(TeamId teamId) =>
        _teamSeasons.FirstOrDefault(ts => ts.TeamId == teamId);
}
