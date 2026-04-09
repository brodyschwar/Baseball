using LeagueService.Domain;
using LeagueService.Domain.Events;
using LeagueService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.League.Events;

namespace LeagueService.Application.Mappers;

/// <summary>
/// Maps internal <see cref="IDomainEvent"/>s to the public
/// <c>Baseball.Contracts.League.Events.*</c> integration events that get serialized
/// into the outbox payload and ultimately published downstream.
/// </summary>
public sealed class LeagueOutboxEventMapper : IOutboxEventMapper
{
    public object ToContract(IDomainEvent domainEvent) => domainEvent switch
    {
        LeagueRegistered e => new Contract.LeagueRegistered(
            LeagueId:     e.LeagueId.Value,
            Name:         e.Name,
            Abbreviation: e.Abbreviation,
            OccurredAt:   e.OccurredAt),

        LeagueRenamed e => new Contract.LeagueRenamed(
            LeagueId:   e.LeagueId.Value,
            OldName:    e.OldName,
            NewName:    e.NewName,
            OccurredAt: e.OccurredAt),

        LeagueStructureAdded e => new Contract.LeagueStructureAdded(
            LeagueId:      e.LeagueId.Value,
            StructureId:   e.StructureId.Value,
            EffectiveFrom: e.EffectiveFrom,
            OccurredAt:    e.OccurredAt),

        LeagueStructureDeactivated e => new Contract.LeagueStructureDeactivated(
            LeagueId:    e.LeagueId.Value,
            StructureId: e.StructureId.Value,
            EffectiveTo: e.EffectiveTo,
            OccurredAt:  e.OccurredAt),

        ConferenceAdded e => new Contract.ConferenceAdded(
            LeagueId:       e.LeagueId.Value,
            StructureId:    e.StructureId.Value,
            ConferenceId:   e.ConferenceId.Value,
            ConferenceName: e.ConferenceName,
            OccurredAt:     e.OccurredAt),

        ConferenceRenamed e => new Contract.ConferenceRenamed(
            LeagueId:     e.LeagueId.Value,
            StructureId:  e.StructureId.Value,
            ConferenceId: e.ConferenceId.Value,
            OldName:      e.OldName,
            NewName:      e.NewName,
            OccurredAt:   e.OccurredAt),

        DivisionAdded e => new Contract.DivisionAdded(
            LeagueId:     e.LeagueId.Value,
            StructureId:  e.StructureId.Value,
            ConferenceId: e.ConferenceId.Value,
            DivisionId:   e.DivisionId.Value,
            DivisionName: e.DivisionName,
            OccurredAt:   e.OccurredAt),

        DivisionRenamed e => new Contract.DivisionRenamed(
            LeagueId:     e.LeagueId.Value,
            StructureId:  e.StructureId.Value,
            ConferenceId: e.ConferenceId.Value,
            DivisionId:   e.DivisionId.Value,
            OldName:      e.OldName,
            NewName:      e.NewName,
            OccurredAt:   e.OccurredAt),

        LeagueExternalIdAssigned e => new Contract.LeagueExternalIdAssigned(
            LeagueId:   e.LeagueId.Value,
            Source:     (Contract.LeagueExternalIdSource)(int)e.Source,
            Value:      e.Value,
            OccurredAt: e.OccurredAt),

        LeagueExternalIdRemoved e => new Contract.LeagueExternalIdRemoved(
            LeagueId:   e.LeagueId.Value,
            Source:     (Contract.LeagueExternalIdSource)(int)e.Source,
            OccurredAt: e.OccurredAt),

        _ => throw new InvalidOperationException(
            $"No outbox contract mapping defined for domain event '{domainEvent.GetType().Name}'.")
    };
}
