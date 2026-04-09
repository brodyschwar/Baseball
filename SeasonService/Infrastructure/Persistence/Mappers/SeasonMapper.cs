using ErrorOr;
using SeasonService.Infrastructure.Abstractions.Mapping;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Domain → persistence mapper. Reconciles the <c>TeamSeasons</c> child collection
/// in place so EF Core's change tracker observes the correct INSERT/UPDATE/DELETE
/// diff at <c>SaveChanges</c> time.
/// </summary>
public sealed class SeasonMapper : IMapper<DomainSeason, SeasonPersistenceModel>
{
    public ErrorOr<Success> Map(DomainSeason aggregate, SeasonPersistenceModel model)
    {
        model.LeagueId = aggregate.LeagueId.Value;
        model.Year     = aggregate.Year;

        ReconcileTeamSeasons(aggregate, model);

        return Result.Success;
    }

    private static void ReconcileTeamSeasons(DomainSeason aggregate, SeasonPersistenceModel model)
    {
        // Key: (TeamId, LeagueId, Year)
        var desired = aggregate.TeamSeasons
            .ToDictionary(ts => (ts.TeamId.Value, ts.SeasonId.LeagueId.Value, ts.SeasonId.Year));

        // Drop team seasons no longer present on the aggregate.
        model.TeamSeasons.RemoveAll(existing =>
            !desired.ContainsKey((existing.TeamId, existing.LeagueId, existing.Year)));

        // Update survivors in place — division/conference could theoretically be corrected.
        foreach (var existing in model.TeamSeasons)
        {
            var domain = desired[(existing.TeamId, existing.LeagueId, existing.Year)];
            existing.DivisionId   = domain.DivisionId.Value;
            existing.ConferenceId = domain.ConferenceId.Value;
        }

        // Add brand-new team seasons.
        var existingKeys = model.TeamSeasons
            .Select(ts => (ts.TeamId, ts.LeagueId, ts.Year))
            .ToHashSet();

        foreach (var domainTs in aggregate.TeamSeasons)
        {
            var key = (domainTs.TeamId.Value, domainTs.SeasonId.LeagueId.Value, domainTs.SeasonId.Year);
            if (existingKeys.Contains(key)) continue;

            model.TeamSeasons.Add(new TeamSeasonPersistenceModel
            {
                TeamId      = domainTs.TeamId.Value,
                LeagueId    = domainTs.SeasonId.LeagueId.Value,
                Year        = domainTs.SeasonId.Year,
                DivisionId  = domainTs.DivisionId.Value,
                ConferenceId = domainTs.ConferenceId.Value
            });
        }
    }
}
