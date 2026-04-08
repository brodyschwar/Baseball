using PlayerService.Domain.Enums;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Presentation.Abstractions;
using PlayerService.Presentation.Extensions;
using ProtoPeriod = Baseball.Contracts.Player.V1.PlayerStatusPeriod;

namespace PlayerService.Presentation.GRPC.Player.Translators;

public sealed class PlayerStatusPeriodTranslator : ITranslator<PlayerStatusPeriodPersistenceModel, ProtoPeriod>
{
    public ProtoPeriod Translate(PlayerStatusPeriodPersistenceModel source) => new()
    {
        PeriodId      = source.Id.ToString(),
        Status        = ((PlayerStatus)source.Status).ToProto(),
        EffectiveFrom = source.EffectiveFrom.ToProtoDate(),
        EffectiveTo   = source.EffectiveTo.ToProtoDateOrUnset()
    };
}
