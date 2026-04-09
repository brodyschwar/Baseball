using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.Season;

/// <summary>
/// A team's enrollment in a specific season, capturing the division and conference
/// alignment that was in effect for that year. Owned by the <see cref="Season"/>
/// aggregate; never constructed or mutated outside of it.
/// </summary>
public class TeamSeason : Entity<TeamSeasonId>
{
    public TeamSeason(
        TeamSeasonId id,
        DivisionId divisionId,
        ConferenceId conferenceId)
        : base(id)
    {
        DivisionId = divisionId;
        ConferenceId = conferenceId;
    }

    /// <summary>The team participating in this season. Derived from the composite id.</summary>
    public TeamId TeamId => Id.TeamId;

    /// <summary>Back-reference to the owning season. Derived from the composite id.</summary>
    public SeasonId SeasonId => Id.SeasonId;

    /// <summary>The division the team was assigned to for this season.</summary>
    public DivisionId DivisionId { get; }

    /// <summary>
    /// The conference the team played in for this season. Stored as a denormalized
    /// convenience — derived from DivisionId at the command handler level via a
    /// LeagueService call and stored here to avoid repeated cross-service reads on queries.
    /// </summary>
    public ConferenceId ConferenceId { get; }
}
