using ErrorOr;
using TeamService.Domain.Enums;
using TeamService.Domain.Team;
using TeamService.Domain.ValueObjects;
using TeamService.Infrastructure.Abstractions.Mapping;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Reconstructs the <see cref="DomainTeam"/> aggregate from its persisted form via
/// <see cref="DomainTeam.Rehydrate"/>. Does not raise any domain events.
/// </summary>
public sealed class TeamRehydrator : IRehydrator<TeamPersistenceModel, DomainTeam>
{
    public ErrorOr<DomainTeam> Rehydrate(TeamPersistenceModel model)
    {
        var identityHistory = model.IdentityPeriods
            .OrderBy(p => p.EffectiveFrom)
            .Select(p => new TeamIdentityPeriod(
                TeamIdentityPeriodId.FromGuid(p.Id),
                p.City,
                p.Nickname,
                p.Abbreviation,
                p.ChangeReason.HasValue ? (IdentityChangeReason)p.ChangeReason.Value : null,
                p.EffectiveFrom,
                p.EffectiveTo))
            .ToList();

        var aliases = model.Aliases
            .Select(a => new TeamAlias(
                TeamAliasId.FromGuid(a.Id), a.Value, a.Source, a.IsPrimary))
            .ToList();

        var externalIds = model.ExternalIds
            .Select(e => new TeamExternalId((TeamExternalIdSource)e.Source, e.Value))
            .ToList();

        return DomainTeam.Rehydrate(
            id:              TeamId.FromGuid(model.Id),
            identityHistory: identityHistory,
            aliases:         aliases,
            externalIds:     externalIds);
    }
}
