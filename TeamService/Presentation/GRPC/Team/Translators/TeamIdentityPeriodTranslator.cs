using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.Abstractions;
using TeamService.Presentation.Extensions;
using DomainIdentityChangeReason = TeamService.Domain.Enums.IdentityChangeReason;
using ProtoIdentityChangeReason  = Baseball.Contracts.Team.V1.IdentityChangeReason;
using ProtoTeamIdentityPeriod    = Baseball.Contracts.Team.V1.TeamIdentityPeriod;

namespace TeamService.Presentation.GRPC.Team.Translators;

public sealed class TeamIdentityPeriodTranslator
    : ITranslator<TeamIdentityPeriodPersistenceModel, ProtoTeamIdentityPeriod>
{
    public ProtoTeamIdentityPeriod Translate(TeamIdentityPeriodPersistenceModel source)
    {
        var city     = source.City ?? string.Empty;
        var fullName = string.IsNullOrEmpty(city)
            ? source.Nickname
            : $"{city} {source.Nickname}";

        var proto = new ProtoTeamIdentityPeriod
        {
            PeriodId      = source.Id.ToString(),
            City          = city,
            Nickname      = source.Nickname,
            Abbreviation  = source.Abbreviation,
            EffectiveFrom = source.EffectiveFrom.ToProtoDate(),
            EffectiveTo   = source.EffectiveTo.ToProtoDateOrUnset(),
            FullName      = fullName,
            ChangeReason  = source.ChangeReason.HasValue
                ? ((DomainIdentityChangeReason)source.ChangeReason.Value).ToProto()
                : ProtoIdentityChangeReason.Unspecified
        };

        return proto;
    }
}
