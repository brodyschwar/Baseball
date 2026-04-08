using ErrorOr;
using PlayerService.Domain.Enums;
using PlayerService.Domain.Player;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Abstractions.Mapping;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Reconstructs the <see cref="DomainPlayer"/> aggregate from its persisted form via
/// <see cref="DomainPlayer.Rehydrate"/>. Does not raise any domain events.
/// </summary>
public sealed class PlayerRehydrator : IRehydrator<PlayerPersistenceModel, DomainPlayer>
{
    public ErrorOr<DomainPlayer> Rehydrate(PlayerPersistenceModel model)
    {
        var name = new FullName(
            first:  model.FirstName,
            last:   model.LastName,
            middle: model.MiddleName,
            suffix: model.Suffix);

        var birthCity = new BirthCity(
            city:    model.BirthCity,
            country: model.BirthCountry,
            region:  model.BirthRegion);

        var aliases = model.Aliases
            .Select(a => new PlayerAlias(
                PlayerAliasId.FromGuid(a.Id), a.Value, a.Source, a.IsPrimary))
            .ToList();

        var statusHistory = model.StatusPeriods
            .OrderBy(p => p.EffectiveFrom)
            .Select(p => new PlayerStatusPeriod(
                PlayerStatusPeriodId.FromGuid(p.Id),
                (PlayerStatus)p.Status,
                p.EffectiveFrom,
                p.EffectiveTo))
            .ToList();

        var externalIds = model.ExternalIds
            .Select(e => new PlayerExternalId((PlayerExternalIdSource)e.Source, e.Value))
            .ToList();

        return DomainPlayer.Rehydrate(
            id:                 PlayerId.FromGuid(model.Id),
            name:               name,
            dateOfBirth:        model.DateOfBirth,
            birthCity:          birthCity,
            battingHandedness:  (BattingHandedness)model.BattingHandedness,
            throwingHandedness: (ThrowingHandedness)model.ThrowingHandedness,
            heightInches:       model.HeightInches,
            debutDate:          model.DebutDate,
            aliases:            aliases,
            statusHistory:      statusHistory,
            externalIds:        externalIds);
    }
}