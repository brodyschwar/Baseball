using Baseball.Contracts.Player.V1;
using DomainEnums = PlayerService.Domain.Enums;
using DomainVo = PlayerService.Domain.ValueObjects;

namespace PlayerService.Presentation.Extensions;

/// <summary>
/// Stateless conversions between proto wire types and the domain / persistence types.
/// </summary>
public static class ProtoConverters
{
    // ── Date ──────────────────────────────────────────────────────────────────
    /// <summary>A proto Date with year/month/day == 0 is treated as unset.</summary>
    public static bool IsUnset(this Date? date) =>
        date is null or { Year: 0, Month: 0, Day: 0 };

    public static DateOnly ToDateOnly(this Date date) =>
        new(date.Year, date.Month, date.Day);

    public static DateOnly? ToDateOnlyOrNull(this Date? date) =>
        date.IsUnset() ? null : date!.ToDateOnly();

    public static Date ToProtoDate(this DateOnly date) =>
        new() { Year = date.Year, Month = date.Month, Day = date.Day };

    public static Date ToProtoDateOrUnset(this DateOnly? date) =>
        date is { } d ? d.ToProtoDate() : new Date();

    // ── FullName / BirthCity ──────────────────────────────────────────────────
    public static DomainVo.FullName ToDomain(this FullName proto) =>
        new(
            first:  proto.First,
            last:   proto.Last,
            middle: string.IsNullOrEmpty(proto.Middle) ? null : proto.Middle,
            suffix: string.IsNullOrEmpty(proto.Suffix) ? null : proto.Suffix);

    public static FullName ToProto(this DomainVo.FullName name) =>
        new()
        {
            First  = name.First,
            Middle = name.Middle ?? string.Empty,
            Last   = name.Last,
            Suffix = name.Suffix ?? string.Empty
        };

    public static DomainVo.BirthCity ToDomain(this BirthCity proto) =>
        new(
            city:    proto.City,
            country: proto.Country,
            region:  string.IsNullOrEmpty(proto.Region) ? null : proto.Region);

    public static BirthCity ToProto(this DomainVo.BirthCity city) =>
        new()
        {
            City    = city.City,
            Region  = city.Region ?? string.Empty,
            Country = city.Country
        };

    // ── Enums (proto ↔ domain) ────────────────────────────────────────────────
    public static DomainEnums.BattingHandedness ToDomain(this BattingHandedness proto) => proto switch
    {
        BattingHandedness.Left   => DomainEnums.BattingHandedness.Left,
        BattingHandedness.Right  => DomainEnums.BattingHandedness.Right,
        BattingHandedness.Switch => DomainEnums.BattingHandedness.Switch,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified batting handedness.")
    };

    public static BattingHandedness ToProto(this DomainEnums.BattingHandedness domain) => domain switch
    {
        DomainEnums.BattingHandedness.Left   => BattingHandedness.Left,
        DomainEnums.BattingHandedness.Right  => BattingHandedness.Right,
        DomainEnums.BattingHandedness.Switch => BattingHandedness.Switch,
        _ => BattingHandedness.Unspecified
    };

    public static DomainEnums.ThrowingHandedness ToDomain(this ThrowingHandedness proto) => proto switch
    {
        ThrowingHandedness.Left   => DomainEnums.ThrowingHandedness.Left,
        ThrowingHandedness.Right  => DomainEnums.ThrowingHandedness.Right,
        ThrowingHandedness.Switch => DomainEnums.ThrowingHandedness.Switch,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified throwing handedness.")
    };

    public static ThrowingHandedness ToProto(this DomainEnums.ThrowingHandedness domain) => domain switch
    {
        DomainEnums.ThrowingHandedness.Left   => ThrowingHandedness.Left,
        DomainEnums.ThrowingHandedness.Right  => ThrowingHandedness.Right,
        DomainEnums.ThrowingHandedness.Switch => ThrowingHandedness.Switch,
        _ => ThrowingHandedness.Unspecified
    };

    public static DomainEnums.PlayerStatus ToDomain(this PlayerStatus proto) => proto switch
    {
        PlayerStatus.Active   => DomainEnums.PlayerStatus.Active,
        PlayerStatus.Inactive => DomainEnums.PlayerStatus.Inactive,
        PlayerStatus.Retired  => DomainEnums.PlayerStatus.Retired,
        PlayerStatus.Deceased => DomainEnums.PlayerStatus.Deceased,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified player status.")
    };

    public static PlayerStatus ToProto(this DomainEnums.PlayerStatus domain) => domain switch
    {
        DomainEnums.PlayerStatus.Active   => PlayerStatus.Active,
        DomainEnums.PlayerStatus.Inactive => PlayerStatus.Inactive,
        DomainEnums.PlayerStatus.Retired  => PlayerStatus.Retired,
        DomainEnums.PlayerStatus.Deceased => PlayerStatus.Deceased,
        _ => PlayerStatus.Unspecified
    };

    public static DomainEnums.PlayerExternalIdSource ToDomain(this PlayerExternalIdSource proto) => proto switch
    {
        PlayerExternalIdSource.MlbStatsApi => DomainEnums.PlayerExternalIdSource.MlbStatsApi,
        PlayerExternalIdSource.Retrosheet  => DomainEnums.PlayerExternalIdSource.Retrosheet,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified player external id source.")
    };

    public static PlayerExternalIdSource ToProto(this DomainEnums.PlayerExternalIdSource domain) => domain switch
    {
        DomainEnums.PlayerExternalIdSource.MlbStatsApi => PlayerExternalIdSource.MlbStatsApi,
        DomainEnums.PlayerExternalIdSource.Retrosheet  => PlayerExternalIdSource.Retrosheet,
        _ => PlayerExternalIdSource.Unspecified
    };
}
