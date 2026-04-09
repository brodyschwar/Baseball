using StadiumService.Domain;
using StadiumService.Domain.Events;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.Stadium.Events;

namespace StadiumService.Application.Mappers;

/// <summary>
/// Maps internal <see cref="IDomainEvent"/>s to the public
/// <c>Baseball.Contracts.Stadium.Events.*</c> integration events that are serialized
/// into the outbox payload and ultimately published downstream via Kafka.
/// </summary>
public sealed class StadiumOutboxEventMapper : IOutboxEventMapper
{
    public object ToContract(IDomainEvent domainEvent) => domainEvent switch
    {
        StadiumRegistered e => new Contract.StadiumRegistered(
            StadiumId:          e.StadiumId.Value,
            Name:               e.Name,
            Location:           ToPayload(e.Location),
            OpenedOn:           e.OpenedOn,
            Type:               (Contract.StadiumType)(int)e.Type,
            Orientation:        (Contract.StadiumOrientation)(int)e.Orientation,
            PlayingSurface:     (Contract.PlayingSurfaceType)(int)e.PlayingSurface,
            Elevation:          e.Elevation,
            Capacity:           e.Capacity,
            Dimensions:         ToPayload(e.Dimensions),
            InitialExternalIds: e.InitialExternalIds
                .Select(x => new Contract.StadiumExternalIdEntry(
                    (Contract.StadiumExternalIdSource)(int)x.Source, x.Value))
                .ToList(),
            OccurredAt:         e.OccurredAt),

        StadiumAttributesUpdated e => new Contract.StadiumAttributesUpdated(
            StadiumId:         e.StadiumId.Value,
            OldName:           e.OldName,
            NewName:           e.NewName,
            OldPlayingSurface: (Contract.PlayingSurfaceType)(int)e.OldPlayingSurface,
            NewPlayingSurface: (Contract.PlayingSurfaceType)(int)e.NewPlayingSurface,
            OldCapacity:       e.OldCapacity,
            NewCapacity:       e.NewCapacity,
            OldDimensions:     ToPayload(e.OldDimensions),
            NewDimensions:     ToPayload(e.NewDimensions),
            OccurredAt:        e.OccurredAt),

        StadiumClosed e => new Contract.StadiumClosed(
            StadiumId:  e.StadiumId.Value,
            ClosedOn:   e.ClosedOn,
            OpenedOn:   e.OpenedOn,
            OccurredAt: e.OccurredAt),

        StadiumExternalIdAssigned e => new Contract.StadiumExternalIdAssigned(
            StadiumId:  e.StadiumId.Value,
            Source:     (Contract.StadiumExternalIdSource)(int)e.Source,
            Value:      e.Value,
            OccurredAt: e.OccurredAt),

        StadiumExternalIdRemoved e => new Contract.StadiumExternalIdRemoved(
            StadiumId:    e.StadiumId.Value,
            Source:       (Contract.StadiumExternalIdSource)(int)e.Source,
            RemovedValue: e.RemovedValue,
            OccurredAt:   e.OccurredAt),

        _ => throw new InvalidOperationException(
            $"No outbox contract mapping defined for domain event '{domainEvent.GetType().Name}'.")
    };

    private static Contract.LocationPayload ToPayload(Location location) =>
        new(location.City, location.State, location.Country);

    private static Contract.FieldDimensionsPayload? ToPayload(FieldDimensions? dims) =>
        dims is null
            ? null
            : new(dims.LeftField, dims.Center, dims.RightField, dims.LeftCenter, dims.RightCenter);
}
