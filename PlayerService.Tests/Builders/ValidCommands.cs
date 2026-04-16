using PlayerService.Application.Commands.Player.AddPlayerAlias;
using PlayerService.Application.Commands.Player.AssignPlayerExternalId;
using PlayerService.Application.Commands.Player.ChangePlayerStatus;
using PlayerService.Application.Commands.Player.InsertPlayerStatusPeriod;
using PlayerService.Application.Commands.Player.PromotePlayerAliasToPrimary;
using PlayerService.Application.Commands.Player.RegisterPlayer;
using PlayerService.Application.Commands.Player.RemovePlayerAlias;
using PlayerService.Application.Commands.Player.RemovePlayerExternalId;
using PlayerService.Application.Commands.Player.RemovePlayerStatusPeriod;
using PlayerService.Application.Commands.Player.UpdatePlayerCoreAttributes;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerServiceTests.Builders;

public static class ValidCommands
{
    public static RegisterPlayerCommand RegisterPlayer() => new(
        Name: new FullName("Jackie", "Robinson"),
        DateOfBirth: new DateOnly(1919, 1, 31),
        BirthCity: new BirthCity("Cairo", "GA", "USA"),
        BattingHandedness: BattingHandedness.Right,
        ThrowingHandedness: ThrowingHandedness.Right,
        HeightInches: 71,
        DebutDate: new DateOnly(1947, 4, 15),
        InitialExternalIds: [new PlayerExternalId(PlayerExternalIdSource.Retrosheet, "robij101")]
    );

    public static UpdatePlayerCoreAttributesCommand UpdatePlayerCoreAttributes(PlayerId? playerId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        Name: new FullName("Jack", "Robinson", "Roosevelt", null),
        BirthCity: new BirthCity("Cairo", "Georgia", "USA"),
        HeightInches: 72,
        DebutDate: new DateOnly(1947, 4, 16)
    );

    public static AssignPlayerExternalIdCommand AssignPlayerExternalId(PlayerId? playerId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        ExternalId: new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "42")
    );

    public static RemovePlayerExternalIdCommand RemovePlayerExternalId(PlayerId? playerId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        Source: PlayerExternalIdSource.Retrosheet
    );

    public static AddPlayerAliasCommand AddPlayerAlias(PlayerId? playerId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        Value: "Jackie Robinson",
        Source: "Historical"
    );

    public static RemovePlayerAliasCommand RemovePlayerAlias(PlayerId? playerId = null, PlayerAliasId? aliasId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        AliasId: aliasId ?? PlayerAliasId.New()
    );

    public static PromotePlayerAliasToPrimaryCommand PromotePlayerAliasToPrimary(PlayerId? playerId = null, PlayerAliasId? aliasId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        AliasId: aliasId ?? PlayerAliasId.New()
    );

    public static ChangePlayerStatusCommand ChangePlayerStatus(PlayerId? playerId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        NewStatus: PlayerStatus.Retired,
        EffectiveFrom: new DateOnly(1957, 1, 5)
    );

    public static InsertPlayerStatusPeriodCommand InsertPlayerStatusPeriod(PlayerId? playerId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        Status: PlayerStatus.Inactive,
        EffectiveFrom: new DateOnly(1947, 9, 1),
        EffectiveTo: new DateOnly(1948, 4, 1)
    );

    public static RemovePlayerStatusPeriodCommand RemovePlayerStatusPeriod(
        PlayerId? playerId = null, PlayerStatusPeriodId? periodId = null) => new(
        PlayerId: playerId ?? PlayerId.New(),
        PeriodId: periodId ?? PlayerStatusPeriodId.New()
    );
}
