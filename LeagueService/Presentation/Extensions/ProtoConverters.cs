using Baseball.Contracts.League.V1;
using DomainSource = LeagueService.Domain.Enums.LeagueExternalIdSource;
using ProtoSource = Baseball.Contracts.League.V1.LeagueExternalIdSource;

namespace LeagueService.Presentation.Extensions;

/// <summary>
/// Stateless conversions between the proto wire types and domain / persistence types.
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

    /// <summary>Returns an all-zero Date (unset) when <paramref name="date"/> is null.</summary>
    public static Date ToProtoDateOrUnset(this DateOnly? date) =>
        date is { } d ? d.ToProtoDate() : new Date();

    // ── Enum: LeagueExternalIdSource ──────────────────────────────────────────

    public static DomainSource ToDomain(this ProtoSource proto) =>
        proto switch
        {
            ProtoSource.MlbStatsApi => DomainSource.MlbStatsApi,
            ProtoSource.Retrosheet  => DomainSource.Retrosheet,
            _ => throw new ArgumentOutOfRangeException(nameof(proto), proto,
                "Unspecified league external id source.")
        };

    public static ProtoSource ToProto(this DomainSource domain) =>
        domain switch
        {
            DomainSource.MlbStatsApi => ProtoSource.MlbStatsApi,
            DomainSource.Retrosheet  => ProtoSource.Retrosheet,
            _                        => ProtoSource.Unspecified
        };
}
