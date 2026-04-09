using ErrorOr;
using StadiumService.Infrastructure.Abstractions.Mapping;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Domain → persistence mapper. Mutates the persistence model in place. Child
/// collections (external IDs) are reconciled by source key: entries not present
/// in the domain collection are removed; new entries are added. No in-place value
/// updates are needed because changing a value on an existing source is modeled
/// as remove + assign in the domain.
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

        model.OpenedOn       = aggregate.OpenedOn;
        model.ClosedOn       = aggregate.ClosedOn;
        model.Type           = (int)aggregate.Type;
        model.Orientation    = (int)aggregate.Orientation;
        model.PlayingSurface = (int)aggregate.PlayingSurface;
        model.Elevation      = aggregate.Elevation;
        model.Capacity       = aggregate.Capacity;

        if (aggregate.Dimensions is { } dims)
        {
            model.DimensionsLeftField   = dims.LeftField;
            model.DimensionsLeftCenter  = dims.LeftCenter;
            model.DimensionsCenter      = dims.Center;
            model.DimensionsRightCenter = dims.RightCenter;
            model.DimensionsRightField  = dims.RightField;
        }
        else
        {
            model.DimensionsLeftField   = null;
            model.DimensionsLeftCenter  = null;
            model.DimensionsCenter      = null;
            model.DimensionsRightCenter = null;
            model.DimensionsRightField  = null;
        }

        ReconcileExternalIds(aggregate, model);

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
}
