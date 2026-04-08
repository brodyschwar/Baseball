using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Presentation.Abstractions;
using ProtoAlias = Baseball.Contracts.Player.V1.PlayerAlias;

namespace PlayerService.Presentation.GRPC.Player.Translators;

public sealed class PlayerAliasTranslator : ITranslator<PlayerAliasPersistenceModel, ProtoAlias>
{
    public ProtoAlias Translate(PlayerAliasPersistenceModel source) => new()
    {
        AliasId         = source.Id.ToString(),
        Value           = source.Value,
        NormalizedValue = source.NormalizedValue,
        Source          = source.Source ?? string.Empty,
        IsPrimary       = source.IsPrimary
    };
}
