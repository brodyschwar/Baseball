using PlayerService.Domain.Enums;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Presentation.Abstractions;
using PlayerService.Presentation.Extensions;
using ProtoPlayer = Baseball.Contracts.Player.V1.Player;
using ProtoFullName = Baseball.Contracts.Player.V1.FullName;
using ProtoBirthCity = Baseball.Contracts.Player.V1.BirthCity;
using ProtoExternalId = Baseball.Contracts.Player.V1.PlayerExternalId;

namespace PlayerService.Presentation.GRPC.Player.Translators;

/// <summary>
/// Persistence model → proto Player message. Computes <c>current_status</c> from the
/// open status period (the row with <c>EffectiveTo == null</c>).
/// </summary>
public sealed class PlayerTranslator(
    ITranslator<PlayerStatusPeriodPersistenceModel, Baseball.Contracts.Player.V1.PlayerStatusPeriod> _periodTranslator,
    ITranslator<PlayerAliasPersistenceModel, Baseball.Contracts.Player.V1.PlayerAlias> _aliasTranslator)
    : ITranslator<PlayerPersistenceModel, ProtoPlayer>
{
    public ProtoPlayer Translate(PlayerPersistenceModel source)
    {
        var openPeriod = source.StatusPeriods.SingleOrDefault(p => p.EffectiveTo is null);
        var currentStatus = openPeriod is null
            ? Baseball.Contracts.Player.V1.PlayerStatus.Unspecified
            : ((PlayerStatus)openPeriod.Status).ToProto();

        var proto = new ProtoPlayer
        {
            PlayerId = source.Id.ToString(),
            FullName = new ProtoFullName
            {
                First  = source.FirstName,
                Middle = source.MiddleName ?? string.Empty,
                Last   = source.LastName,
                Suffix = source.Suffix ?? string.Empty
            },
            DateOfBirth = source.DateOfBirth.ToProtoDate(),
            BirthCity = new ProtoBirthCity
            {
                City    = source.BirthCity,
                Region  = source.BirthRegion ?? string.Empty,
                Country = source.BirthCountry
            },
            HeightInches       = source.HeightInches ?? 0,
            BattingHandedness  = ((BattingHandedness)source.BattingHandedness).ToProto(),
            ThrowingHandedness = ((ThrowingHandedness)source.ThrowingHandedness).ToProto(),
            DebutDate          = source.DebutDate.ToProtoDateOrUnset(),
            CurrentStatus      = currentStatus
        };

        proto.StatusHistory.AddRange(source.StatusPeriods
            .OrderBy(p => p.EffectiveFrom)
            .Select(_periodTranslator.Translate));

        proto.Aliases.AddRange(source.Aliases.Select(_aliasTranslator.Translate));

        proto.ExternalIds.AddRange(source.ExternalIds.Select(e => new ProtoExternalId
        {
            Source = ((PlayerExternalIdSource)e.Source).ToProto(),
            Value  = e.Value
        }));

        return proto;
    }
}
