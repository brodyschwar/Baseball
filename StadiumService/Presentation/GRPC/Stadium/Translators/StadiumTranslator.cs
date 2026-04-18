using Baseball.Contracts.Stadium.V1;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Presentation.Abstractions;
using StadiumService.Presentation.Extensions;
using DomainEnums = StadiumService.Domain.Enums;
using ProtoStadium = Baseball.Contracts.Stadium.V1.Stadium;
using ProtoExternalId = Baseball.Contracts.Stadium.V1.StadiumExternalId;

namespace StadiumService.Presentation.GRPC.Stadium.Translators;

/// <summary>
/// Persistence model → proto <see cref="ProtoStadium"/> message. Includes external IDs.
/// The caller must ensure ExternalIds and AttributePeriods are loaded (eager-loaded via Include).
/// Physical attributes are sourced from the currently-open attribute period.
/// </summary>
public sealed class StadiumTranslator : ITranslator<StadiumPersistenceModel, ProtoStadium>
{
    public ProtoStadium Translate(StadiumPersistenceModel source)
    {
        var current = source.AttributePeriods.Single(p => p.EffectiveTo == null);

        FieldDimensions? dimensions = null;
        if (current.DimensionsLeftField is not null
            && current.DimensionsCenter is not null
            && current.DimensionsRightField is not null)
        {
            dimensions = new FieldDimensions
            {
                LeftField   = current.DimensionsLeftField.Value,
                Center      = current.DimensionsCenter.Value,
                RightField  = current.DimensionsRightField.Value,
                LeftCenter  = current.DimensionsLeftCenter ?? 0,
                RightCenter = current.DimensionsRightCenter ?? 0,
            };
        }

        var proto = new ProtoStadium
        {
            StadiumId      = source.Id.ToString(),
            Name           = source.Name,
            Location       = new Location
            {
                City    = source.LocationCity,
                State   = source.LocationState ?? string.Empty,
                Country = source.LocationCountry
            },
            OpenedOn       = source.OpenedOn.ToProtoDate(),
            ClosedOn       = source.ClosedOn?.ToProtoDate(),
            Type           = ((DomainEnums.RoofType)current.RoofType).ToProto(),
            Orientation    = ((DomainEnums.StadiumOrientation)source.Orientation).ToProto(),
            PlayingSurface = ((DomainEnums.PlayingSurfaceType)current.PlayingSurface).ToProto(),
            Elevation      = source.Elevation,
            Capacity       = current.Capacity,
            Dimensions     = dimensions,
        };

        proto.ExternalIds.AddRange(source.ExternalIds.Select(e => new ProtoExternalId
        {
            Source = ((DomainEnums.StadiumExternalIdSource)e.Source).ToProto(),
            Value  = e.Value,
        }));

        return proto;
    }
}
