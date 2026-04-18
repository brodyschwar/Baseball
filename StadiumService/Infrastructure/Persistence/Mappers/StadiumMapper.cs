using ErrorOr;
using StadiumService.Infrastructure.Abstractions.Mapping;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;
using DomainPeriod  = StadiumService.Domain.Stadium.StadiumAttributesPeriod;

namespace StadiumService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Domain → persistence mapper. Mutates the persistence model in place.
///
/// External IDs: reconciled by source key — entries not present in the domain
/// collection are removed; new entries are added. No in-place updates needed
/// because changing a value on an existing source is remove + assign in the domain.
///
/// Attribute periods: reconciled by period GUID. Survivors have EffectiveTo
/// updated in-place (the only mutable field). New periods are appended.
/// Removed periods use per-item Remove() so EF Core tracks the deletion correctly
/// for app-generated GUID PKs with ValueGeneratedNever().
/// </summary>
public sealed class StadiumMapper : IMapper<DomainStadium, StadiumPersistenceModel>
{
    public ErrorOr<Success> Map(DomainStadium aggregate, StadiumPersistenceModel model)
    {
        model.Id   = aggregate.Id.Value;
        model.Name = aggregate.Name;

        model.LocationCity    = aggregate.Location.City;
        model.LocationState   = aggregate.Location.State;
        model.LocationCountry = aggregate.Location.Country;

        model.OpenedOn    = aggregate.OpenedOn;
        model.ClosedOn    = aggregate.ClosedOn;
        model.Orientation = (int)aggregate.Orientation;
        model.Elevation   = aggregate.Elevation;

        ReconcileExternalIds(aggregate, model);
        ReconcileAttributePeriods(aggregate, model);

        return Result.Success;
    }

    private static void ReconcileExternalIds(DomainStadium aggregate, StadiumPersistenceModel model)
    {
        var desired = aggregate.ExternalIds.ToDictionary(e => (int)e.Source);

        // Drop sources no longer present on the aggregate.
        model.ExternalIds.RemoveAll(existing => !desired.ContainsKey(existing.Source));

        // Add sources that are new since the model was last loaded.
        var existingSources = model.ExternalIds.Select(e => e.Source).ToHashSet();
        foreach (var ext in aggregate.ExternalIds)
        {
            if (existingSources.Contains((int)ext.Source)) continue;
            model.ExternalIds.Add(new StadiumExternalIdPersistenceModel
            {
                StadiumId = aggregate.Id.Value,
                Source    = (int)ext.Source,
                Value     = ext.Value
            });
        }
    }

    private static void ReconcileAttributePeriods(DomainStadium aggregate, StadiumPersistenceModel model)
    {
        var desired = aggregate.AttributePeriods.ToDictionary(p => p.Id.Value);

        // Remove periods no longer in the aggregate (use per-item Remove for EF tracking).
        foreach (var existing in model.AttributePeriods.ToList())
        {
            if (!desired.ContainsKey(existing.Id))
                model.AttributePeriods.Remove(existing);
        }

        // Update survivors (EffectiveTo may have been set when the period was closed).
        var existingById = model.AttributePeriods.ToDictionary(p => p.Id);
        foreach (var period in aggregate.AttributePeriods)
        {
            if (existingById.TryGetValue(period.Id.Value, out var pm))
            {
                pm.EffectiveTo = period.EffectiveTo;
            }
            else
            {
                model.AttributePeriods.Add(ToPersistenceModel(aggregate.Id.Value, period));
            }
        }
    }

    private static StadiumAttributesPeriodPersistenceModel ToPersistenceModel(
        Guid stadiumId, DomainPeriod period) =>
        new()
        {
            Id             = period.Id.Value,
            StadiumId      = stadiumId,
            PlayingSurface = (int)period.PlayingSurface,
            RoofType       = (int)period.RoofType,
            Capacity       = period.Capacity,
            DimensionsLeftField   = period.Dimensions?.LeftField,
            DimensionsLeftCenter  = period.Dimensions?.LeftCenter,
            DimensionsCenter      = period.Dimensions?.Center,
            DimensionsRightCenter = period.Dimensions?.RightCenter,
            DimensionsRightField  = period.Dimensions?.RightField,
            EffectiveFrom  = period.EffectiveFrom,
            EffectiveTo    = period.EffectiveTo,
        };
}
