using ErrorOr;
using TeamService.Infrastructure.Abstractions.Mapping;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Domain → persistence mapper. Mutates the persistence model in place. Child
/// collections are reconciled by clearing and repopulating: when the persistence
/// model was loaded with <c>.Include()</c>, EF Core's change tracker observes the
/// difference between the original and the new collection and emits the right
/// INSERT/UPDATE/DELETE statements at <c>SaveChanges</c>.
/// </summary>
public sealed class TeamMapper : IMapper<DomainTeam, TeamPersistenceModel>
{
    public ErrorOr<Success> Map(DomainTeam aggregate, TeamPersistenceModel model)
    {
        model.Id = aggregate.Id.Value;

        ReconcileIdentityPeriods(aggregate, model);
        ReconcileAliases(aggregate, model);
        ReconcileExternalIds(aggregate, model);

        return Result.Success;
    }

    private static void ReconcileIdentityPeriods(DomainTeam aggregate, TeamPersistenceModel model)
    {
        var desired = aggregate.IdentityHistory.ToDictionary(p => p.Id.Value);

        // Use Remove() per item, not RemoveAll() — RemoveAll() bypasses EF Core's
        // relationship tracking and causes subsequent Add() calls to be treated as
        // Modified (UPDATE) instead of Added (INSERT), producing a concurrency exception.
        foreach (var toRemove in model.IdentityPeriods.Where(p => !desired.ContainsKey(p.Id)).ToList())
            model.IdentityPeriods.Remove(toRemove);

        foreach (var existing in model.IdentityPeriods)
        {
            var domain = desired[existing.Id];
            existing.TeamId        = aggregate.Id.Value;
            existing.City          = domain.City;
            existing.Nickname      = domain.Nickname;
            existing.Abbreviation  = domain.Abbreviation;
            existing.ChangeReason  = domain.ChangeReason.HasValue ? (int)domain.ChangeReason.Value : null;
            existing.EffectiveFrom = domain.EffectiveFrom;
            existing.EffectiveTo   = domain.EffectiveTo;
        }

        var existingIds = model.IdentityPeriods.Select(p => p.Id).ToHashSet();
        foreach (var period in aggregate.IdentityHistory)
        {
            if (existingIds.Contains(period.Id.Value)) continue;
            model.IdentityPeriods.Add(new TeamIdentityPeriodPersistenceModel
            {
                Id            = period.Id.Value,
                TeamId        = aggregate.Id.Value,
                City          = period.City,
                Nickname      = period.Nickname,
                Abbreviation  = period.Abbreviation,
                ChangeReason  = period.ChangeReason.HasValue ? (int)period.ChangeReason.Value : null,
                EffectiveFrom = period.EffectiveFrom,
                EffectiveTo   = period.EffectiveTo
            });
        }
    }

    private static void ReconcileAliases(DomainTeam aggregate, TeamPersistenceModel model)
    {
        var desired = aggregate.Aliases.ToDictionary(a => a.Id.Value);

        foreach (var toRemove in model.Aliases.Where(a => !desired.ContainsKey(a.Id)).ToList())
            model.Aliases.Remove(toRemove);

        foreach (var existing in model.Aliases)
        {
            var domain = desired[existing.Id];
            existing.TeamId          = aggregate.Id.Value;
            existing.Value           = domain.Value;
            existing.NormalizedValue = domain.NormalizedValue;
            existing.Source          = domain.Source;
            existing.IsPrimary       = domain.IsPrimary;
        }

        var existingIds = model.Aliases.Select(a => a.Id).ToHashSet();
        foreach (var alias in aggregate.Aliases)
        {
            if (existingIds.Contains(alias.Id.Value)) continue;
            model.Aliases.Add(new TeamAliasPersistenceModel
            {
                Id              = alias.Id.Value,
                TeamId          = aggregate.Id.Value,
                Value           = alias.Value,
                NormalizedValue = alias.NormalizedValue,
                Source          = alias.Source,
                IsPrimary       = alias.IsPrimary
            });
        }
    }

    private static void ReconcileExternalIds(DomainTeam aggregate, TeamPersistenceModel model)
    {
        // External IDs have a composite (TeamId, Source) key — diff by Source.
        var desired = aggregate.ExternalIds.ToDictionary(e => (int)e.Source);

        foreach (var toRemove in model.ExternalIds.Where(e => !desired.ContainsKey(e.Source)).ToList())
            model.ExternalIds.Remove(toRemove);

        foreach (var existing in model.ExternalIds)
        {
            var domain = desired[existing.Source];
            existing.TeamId = aggregate.Id.Value;
            existing.Value  = domain.Value;
        }

        var existingSources = model.ExternalIds.Select(e => e.Source).ToHashSet();
        foreach (var ext in aggregate.ExternalIds)
        {
            if (existingSources.Contains((int)ext.Source)) continue;
            model.ExternalIds.Add(new TeamExternalIdPersistenceModel
            {
                TeamId = aggregate.Id.Value,
                Source = (int)ext.Source,
                Value  = ext.Value
            });
        }
    }
}
