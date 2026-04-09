using ErrorOr;
using SeasonService.Domain.Season;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Abstractions.Mapping;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Reconstructs the <see cref="DomainSeason"/> aggregate from its persisted form via
/// <see cref="DomainSeason.Rehydrate"/>. Does not raise any domain events.
/// </summary>
public sealed class SeasonRehydrator : IRehydrator<SeasonPersistenceModel, DomainSeason>
{
    public ErrorOr<DomainSeason> Rehydrate(SeasonPersistenceModel model)
    {
        var leagueId = LeagueId.From(model.LeagueId);
        var seasonId = new SeasonId(leagueId, model.Year);

        var teamSeasons = model.TeamSeasons
            .Select(ts =>
            {
                var teamId      = TeamId.From(ts.TeamId);
                var tsLeagueId  = LeagueId.From(ts.LeagueId);
                var tsSeasonId  = new SeasonId(tsLeagueId, ts.Year);
                var teamSeasonId = new TeamSeasonId(teamId, tsSeasonId);
                var divisionId  = DivisionId.From(ts.DivisionId);
                var conferenceId = ConferenceId.From(ts.ConferenceId);
                return new TeamSeason(teamSeasonId, divisionId, conferenceId);
            })
            .ToList();

        return DomainSeason.Rehydrate(seasonId, teamSeasons);
    }
}
