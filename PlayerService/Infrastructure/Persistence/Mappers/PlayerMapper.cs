using ErrorOr;
using PlayerService.Infrastructure.Abstractions.Mapping;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Domain → persistence mapper. Mutates the persistence model in place. Child
/// collections are reconciled by clearing and repopulating: when the persistence
/// model was loaded with <c>.Include()</c>, EF Core's change tracker observes the
/// difference between the original and the new collection and emits the right
/// INSERT/UPDATE/DELETE statements at <c>SaveChanges</c>.
/// </summary>
public sealed class PlayerMapper : IMapper<DomainPlayer, PlayerPersistenceModel>
{
    public ErrorOr<Success> Map(DomainPlayer aggregate, PlayerPersistenceModel model)
    {
        model.Id = aggregate.Id.Value;

        model.FirstName  = aggregate.Name.First;
        model.MiddleName = aggregate.Name.Middle;
        model.LastName   = aggregate.Name.Last;
        model.Suffix     = aggregate.Name.Suffix;

        model.DateOfBirth = aggregate.DateOfBirth;

        model.BirthCity    = aggregate.BirthCity.City;
        model.BirthRegion  = aggregate.BirthCity.Region;
        model.BirthCountry = aggregate.BirthCity.Country;

        model.HeightInches       = aggregate.HeightInches;
        model.BattingHandedness  = (int)aggregate.BattingHandedness;
        model.ThrowingHandedness = (int)aggregate.ThrowingHandedness;
        model.DebutDate          = aggregate.DebutDate;

        ReconcileAliases(aggregate, model);
        ReconcileStatusPeriods(aggregate, model);
        ReconcileExternalIds(aggregate, model);

        return Result.Success;
    }

    private static void ReconcileAliases(DomainPlayer aggregate, PlayerPersistenceModel model)
    {
        var desired = aggregate.Aliases.ToDictionary(a => a.Id.Value);

        // Drop aliases that no longer exist on the aggregate.
        // Use Remove() per item, not RemoveAll() — RemoveAll() bypasses EF Core's
        // relationship tracking and causes subsequent Add() calls to be treated as
        // Modified (UPDATE) instead of Added (INSERT), producing a concurrency exception.
        foreach (var toRemove in model.Aliases.Where(e => !desired.ContainsKey(e.Id)).ToList())
            model.Aliases.Remove(toRemove);

        // Update survivors in place so EF tracks them as modified, not deleted+inserted.
        foreach (var existing in model.Aliases)
        {
            var domainAlias = desired[existing.Id];
            existing.PlayerId        = aggregate.Id.Value;
            existing.Value           = domainAlias.Value;
            existing.NormalizedValue = domainAlias.NormalizedValue;
            existing.Source          = domainAlias.Source;
            existing.IsPrimary       = domainAlias.IsPrimary;
        }

        // Add brand-new aliases.
        var existingIds = model.Aliases.Select(a => a.Id).ToHashSet();
        foreach (var alias in aggregate.Aliases)
        {
            if (existingIds.Contains(alias.Id.Value)) continue;
            model.Aliases.Add(new PlayerAliasPersistenceModel
            {
                Id              = alias.Id.Value,
                PlayerId        = aggregate.Id.Value,
                Value           = alias.Value,
                NormalizedValue = alias.NormalizedValue,
                Source          = alias.Source,
                IsPrimary       = alias.IsPrimary
            });
        }
    }

    private static void ReconcileStatusPeriods(DomainPlayer aggregate, PlayerPersistenceModel model)
    {
        var desired = aggregate.StatusHistory.ToDictionary(p => p.Id.Value);

        foreach (var toRemove in model.StatusPeriods.Where(e => !desired.ContainsKey(e.Id)).ToList())
            model.StatusPeriods.Remove(toRemove);

        foreach (var existing in model.StatusPeriods)
        {
            var domainPeriod = desired[existing.Id];
            existing.PlayerId      = aggregate.Id.Value;
            existing.Status        = (int)domainPeriod.Status;
            existing.EffectiveFrom = domainPeriod.EffectiveFrom;
            existing.EffectiveTo   = domainPeriod.EffectiveTo;
        }

        var existingIds = model.StatusPeriods.Select(p => p.Id).ToHashSet();
        foreach (var period in aggregate.StatusHistory)
        {
            if (existingIds.Contains(period.Id.Value)) continue;
            model.StatusPeriods.Add(new PlayerStatusPeriodPersistenceModel
            {
                Id            = period.Id.Value,
                PlayerId      = aggregate.Id.Value,
                Status        = (int)period.Status,
                EffectiveFrom = period.EffectiveFrom,
                EffectiveTo   = period.EffectiveTo
            });
        }
    }

    private static void ReconcileExternalIds(DomainPlayer aggregate, PlayerPersistenceModel model)
    {
        // External ids have a composite (PlayerId, Source) key — diff by Source.
        var desired = aggregate.ExternalIds.ToDictionary(e => (int)e.Source);

        foreach (var toRemove in model.ExternalIds.Where(e => !desired.ContainsKey(e.Source)).ToList())
            model.ExternalIds.Remove(toRemove);

        foreach (var existing in model.ExternalIds)
        {
            var domainId = desired[existing.Source];
            existing.PlayerId = aggregate.Id.Value;
            existing.Value    = domainId.Value;
        }

        var existingSources = model.ExternalIds.Select(e => e.Source).ToHashSet();
        foreach (var ext in aggregate.ExternalIds)
        {
            if (existingSources.Contains((int)ext.Source)) continue;
            model.ExternalIds.Add(new PlayerExternalIdPersistenceModel
            {
                PlayerId = aggregate.Id.Value,
                Source   = (int)ext.Source,
                Value    = ext.Value
            });
        }
    }
}
