using PlayerService.Domain;
using PlayerService.Domain.Events;
using PlayerService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.Player.Events;
using DomainVo = PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Mappers;

/// <summary>
/// Maps internal <see cref="IDomainEvent"/>s to the public
/// <c>Baseball.Contracts.Player.Events.*</c> integration events that get serialized
/// into the outbox payload and ultimately published downstream.
/// </summary>
public sealed class PlayerOutboxEventMapper : IOutboxEventMapper
{
    public object ToContract(IDomainEvent domainEvent) => domainEvent switch
    {
        PlayerRegistered e => new Contract.PlayerRegistered(
            PlayerId: e.PlayerId.Value,
            FullName: ToPayload(e.Name),
            DateOfBirth: e.DateOfBirth,
            BirthCity: ToPayload(e.BirthCity),
            HeightInches: e.HeightInches,
            BattingHandedness: (Contract.BattingHandedness)(int)e.BattingHandedness,
            ThrowingHandedness: (Contract.ThrowingHandedness)(int)e.ThrowingHandedness,
            DebutDate: e.DebutDate,
            InitialExternalIds: e.InitialExternalIds
                .Select(x => new Contract.PlayerExternalIdAssignedEntry(
                    (Contract.PlayerExternalIdSource)(int)x.Source, x.Value))
                .ToList(),
            OccurredAt: e.OccurredAt),

        PlayerCoreAttributesUpdated e => new Contract.PlayerCoreAttributesUpdated(
            PlayerId: e.PlayerId.Value,
            FullName: ToPayload(e.Name),
            HeightInches: e.HeightInches,
            DebutDate: e.DebutDate,
            BirthCity: ToPayload(e.BirthCity),
            OccurredAt: e.OccurredAt),

        PlayerExternalIdAssigned e => new Contract.PlayerExternalIdAssigned(
            PlayerId: e.PlayerId.Value,
            Source: (Contract.PlayerExternalIdSource)(int)e.Source,
            Value: e.Value,
            OccurredAt: e.OccurredAt),

        PlayerExternalIdRemoved e => new Contract.PlayerExternalIdRemoved(
            PlayerId: e.PlayerId.Value,
            Source: (Contract.PlayerExternalIdSource)(int)e.Source,
            Value: e.Value,
            OccurredAt: e.OccurredAt),

        PlayerAliasAdded e => new Contract.PlayerAliasAdded(
            PlayerId: e.PlayerId.Value,
            AliasId: e.AliasId.Value,
            Value: e.Value,
            NormalizedValue: e.NormalizedValue,
            Source: e.Source,
            IsPrimary: e.IsPrimary,
            OccurredAt: e.OccurredAt),

        PlayerAliasRemoved e => new Contract.PlayerAliasRemoved(
            PlayerId: e.PlayerId.Value,
            AliasId: e.AliasId.Value,
            OccurredAt: e.OccurredAt),

        PlayerAliasPromoted e => new Contract.PlayerAliasPromoted(
            PlayerId: e.PlayerId.Value,
            PromotedAliasId: e.PromotedAliasId.Value,
            DemotedAliasId: e.DemotedAliasId.Value,
            OccurredAt: e.OccurredAt),

        PlayerStatusChanged e => new Contract.PlayerStatusChanged(
            PlayerId: e.PlayerId.Value,
            PreviousStatus: (Contract.PlayerStatus)(int)e.PreviousStatus,
            NewStatus: (Contract.PlayerStatus)(int)e.NewStatus,
            EffectiveFrom: e.EffectiveFrom,
            OccurredAt: e.OccurredAt),

        PlayerStatusPeriodInserted e => new Contract.PlayerStatusPeriodInserted(
            PlayerId: e.PlayerId.Value,
            Status: (Contract.PlayerStatus)(int)e.Status,
            EffectiveFrom: e.EffectiveFrom,
            EffectiveTo: e.EffectiveTo,
            OccurredAt: e.OccurredAt),

        PlayerStatusPeriodRemoved e => new Contract.PlayerStatusPeriodRemoved(
            PlayerId: e.PlayerId.Value,
            RemovedPeriodId: e.RemovedPeriodId.Value,
            RemovedStatus: (Contract.PlayerStatus)(int)e.RemovedStatus,
            AbsorbingPeriodId: e.AbsorbingPeriodId.Value,
            AbsorbingEffectiveFrom: e.AbsorbingEffectiveFrom,
            AbsorbingEffectiveTo: e.AbsorbingEffectiveTo,
            OccurredAt: e.OccurredAt),

        _ => throw new InvalidOperationException(
            $"No outbox contract mapping defined for domain event '{domainEvent.GetType().Name}'.")
    };

    private static Contract.FullNamePayload ToPayload(DomainVo.FullName name) =>
        new(name.First, name.Middle, name.Last, name.Suffix);

    private static Contract.BirthCityPayload ToPayload(DomainVo.BirthCity city) =>
        new(city.City, city.Region, city.Country);
}
