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
/// The caller must ensure ExternalIds are loaded (eager-loaded via Include).
/// </summary>
public sealed class StadiumTranslator : ITranslator<StadiumPersistenceModel, ProtoStadium>
{
    public ProtoStadium Translate(StadiumPersistenceModel source)
    {
        FieldDimensions? dimensions = null;
        if (source.DimensionsLeftField is not null
            && source.DimensionsCenter is not null
            && source.DimensionsRightField is not null)
        {
            dimensions = new FieldDimensions
            {
                LeftField   = source.DimensionsLeftField.Value,
                Center      = source.DimensionsCenter.Value,
                RightField  = source.DimensionsRightField.Value,
                LeftCenter  = source.DimensionsLeftCenter ?? 0,
                RightCenter = source.DimensionsRightCenter ?? 0,
            };
        }

        var proto = new ProtoStadium
        {
            StadiumId       = source.Id.ToString(),
            Name            = source.Name,
            Location        = new Location
            {
                City    = source.LocationCity,
                State   = source.LocationState ?? string.Empty,
                Country = source.LocationCountry
            },
            OpenedOn        = source.OpenedOn.ToProtoDate(),
            ClosedOn        = source.ClosedOn?.ToProtoDate(),
            Type            = ((DomainEnums.StadiumType)source.Type).ToProto(),
            Orientation     = ((DomainEnums.StadiumOrientation)source.Orientation).ToProto(),
            PlayingSurface  = ((DomainEnums.PlayingSurfaceType)source.PlayingSurface).ToProto(),
            Elevation       = source.Elevation,
            Capacity        = source.Capacity,
            Dimensions      = dimensions,
        };

        proto.ExternalIds.AddRange(source.ExternalIds.Select(e => new ProtoExternalId
        {
            Source = ((DomainEnums.StadiumExternalIdSource)e.Source).ToProto(),
            Value  = e.Value,
        }));

        return proto;
    }
}
