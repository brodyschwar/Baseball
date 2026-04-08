using TeamService.Domain;
using TeamService.Domain.Events;
using TeamService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.Team.Events;

namespace TeamService.Application.Mappers;

/// <summary>
/// Maps internal <see cref="IDomainEvent"/>s to the public
/// <c>Baseball.Contracts.Team.Events.*</c> integration events that get serialized
/// into the outbox payload and ultimately published downstream.
/// </summary>
public sealed class TeamOutboxEventMapper : IOutboxEventMapper
{
    public object ToContract(IDomainEvent domainEvent) => domainEvent switch
    {
        TeamRegistered e => new Contract.TeamRegistered(
            TeamId: e.TeamId.Value,
            City: e.City,
            Nickname: e.Nickname,
            Abbreviation: e.Abbreviation,
            EffectiveFrom: e.EffectiveFrom,
            InitialExternalIds: e.InitialExternalIds
                .Select(x => new Contract.TeamExternalIdPayload(
                    (Contract.TeamExternalIdSource)(int)x.Source, x.Value))
                .ToList(),
            OccurredAt: e.OccurredAt),

        TeamIdentityChanged e => new Contract.TeamIdentityChanged(
            TeamId: e.TeamId.Value,
            OldCity: e.OldCity,
            OldNickname: e.OldNickname,
            OldAbbreviation: e.OldAbbreviation,
            NewCity: e.NewCity,
            NewNickname: e.NewNickname,
            NewAbbreviation: e.NewAbbreviation,
            EffectiveFrom: e.EffectiveFrom,
            ChangeReason: (Contract.IdentityChangeReason)(int)e.ChangeReason,
            OccurredAt: e.OccurredAt),

        TeamExternalIdAssigned e => new Contract.TeamExternalIdAssigned(
            TeamId: e.TeamId.Value,
            Source: (Contract.TeamExternalIdSource)(int)e.Source,
            Value: e.Value,
            OccurredAt: e.OccurredAt),

        TeamExternalIdRemoved e => new Contract.TeamExternalIdRemoved(
            TeamId: e.TeamId.Value,
            Source: (Contract.TeamExternalIdSource)(int)e.Source,
            Value: e.Value,
            OccurredAt: e.OccurredAt),

        TeamAliasAdded e => new Contract.TeamAliasAdded(
            TeamId: e.TeamId.Value,
            AliasId: e.AliasId.Value,
            Value: e.Value,
            NormalizedValue: e.NormalizedValue,
            Source: e.Source,
            IsPrimary: e.IsPrimary,
            OccurredAt: e.OccurredAt),

        TeamAliasRemoved e => new Contract.TeamAliasRemoved(
            TeamId: e.TeamId.Value,
            AliasId: e.AliasId.Value,
            OccurredAt: e.OccurredAt),

        TeamAliasPromoted e => new Contract.TeamAliasPromoted(
            TeamId: e.TeamId.Value,
            PromotedAliasId: e.PromotedAliasId.Value,
            DemotedAliasId: e.DemotedAliasId.Value,
            OccurredAt: e.OccurredAt),

        _ => throw new InvalidOperationException(
            $"No outbox contract mapping defined for domain event '{domainEvent.GetType().Name}'.")
    };
}
