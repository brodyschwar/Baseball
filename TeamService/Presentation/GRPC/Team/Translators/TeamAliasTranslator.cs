using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.Abstractions;
using ProtoTeamAlias = Baseball.Contracts.Team.V1.TeamAlias;

namespace TeamService.Presentation.GRPC.Team.Translators;

public sealed class TeamAliasTranslator : ITranslator<TeamAliasPersistenceModel, ProtoTeamAlias>
{
    public ProtoTeamAlias Translate(TeamAliasPersistenceModel source) => new()
    {
        AliasId         = source.Id.ToString(),
        Value           = source.Value,
        NormalizedValue = source.NormalizedValue,
        Source          = source.Source ?? string.Empty,
        IsPrimary       = source.IsPrimary
    };
}
