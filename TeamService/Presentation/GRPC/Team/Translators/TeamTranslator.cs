using TeamService.Domain.Enums;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.Abstractions;
using TeamService.Presentation.Extensions;
using ProtoTeam              = Baseball.Contracts.Team.V1.Team;
using ProtoTeamIdentityPeriod = Baseball.Contracts.Team.V1.TeamIdentityPeriod;
using ProtoTeamAlias          = Baseball.Contracts.Team.V1.TeamAlias;
using ProtoTeamExternalId     = Baseball.Contracts.Team.V1.TeamExternalId;

namespace TeamService.Presentation.GRPC.Team.Translators;

/// <summary>
/// Persistence model → proto Team message. Computes <c>current_full_name</c> and
/// <c>current_abbreviation</c> from the open identity period (EffectiveTo == null).
/// </summary>
public sealed class TeamTranslator(
    ITranslator<TeamIdentityPeriodPersistenceModel, ProtoTeamIdentityPeriod> _periodTranslator,
    ITranslator<TeamAliasPersistenceModel, ProtoTeamAlias> _aliasTranslator)
    : ITranslator<TeamPersistenceModel, ProtoTeam>
{
    public ProtoTeam Translate(TeamPersistenceModel source)
    {
        var openPeriod = source.IdentityPeriods.SingleOrDefault(p => p.EffectiveTo is null);
        var currentCity     = openPeriod?.City ?? string.Empty;
        var currentNickname = openPeriod?.Nickname ?? string.Empty;
        var currentFullName = string.IsNullOrEmpty(currentCity)
            ? currentNickname
            : $"{currentCity} {currentNickname}";

        var proto = new ProtoTeam
        {
            TeamId              = source.Id.ToString(),
            CurrentFullName     = currentFullName,
            CurrentAbbreviation = openPeriod?.Abbreviation ?? string.Empty
        };

        proto.IdentityHistory.AddRange(
            source.IdentityPeriods
                  .OrderBy(p => p.EffectiveFrom)
                  .Select(_periodTranslator.Translate));

        proto.Aliases.AddRange(source.Aliases.Select(_aliasTranslator.Translate));

        proto.ExternalIds.AddRange(source.ExternalIds.Select(e => new ProtoTeamExternalId
        {
            Source = ((TeamExternalIdSource)e.Source).ToProto(),
            Value  = e.Value
        }));

        return proto;
    }
}
