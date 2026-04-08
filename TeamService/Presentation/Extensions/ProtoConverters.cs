using Baseball.Contracts.Team.V1;
using DomainEnums = TeamService.Domain.Enums;

namespace TeamService.Presentation.Extensions;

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

    // ── TeamExternalIdSource ──────────────────────────────────────────────────
    public static DomainEnums.TeamExternalIdSource ToDomain(this TeamExternalIdSource proto) => proto switch
    {
        TeamExternalIdSource.MlbStatsApi => DomainEnums.TeamExternalIdSource.MlbStatsApi,
        TeamExternalIdSource.Retrosheet  => DomainEnums.TeamExternalIdSource.Retrosheet,
        TeamExternalIdSource.RetroId     => DomainEnums.TeamExternalIdSource.RetroId,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified team external id source.")
    };

    public static TeamExternalIdSource ToProto(this DomainEnums.TeamExternalIdSource domain) => domain switch
    {
        DomainEnums.TeamExternalIdSource.MlbStatsApi => TeamExternalIdSource.MlbStatsApi,
        DomainEnums.TeamExternalIdSource.Retrosheet  => TeamExternalIdSource.Retrosheet,
        DomainEnums.TeamExternalIdSource.RetroId     => TeamExternalIdSource.RetroId,
        _ => TeamExternalIdSource.Unspecified
    };

    // ── IdentityChangeReason ──────────────────────────────────────────────────
    public static DomainEnums.IdentityChangeReason ToDomain(this IdentityChangeReason proto) => proto switch
    {
        IdentityChangeReason.Relocation => DomainEnums.IdentityChangeReason.Relocation,
        IdentityChangeReason.Rebrand    => DomainEnums.IdentityChangeReason.Rebrand,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified identity change reason.")
    };

    public static IdentityChangeReason ToProto(this DomainEnums.IdentityChangeReason domain) => domain switch
    {
        DomainEnums.IdentityChangeReason.Relocation => IdentityChangeReason.Relocation,
        DomainEnums.IdentityChangeReason.Rebrand    => IdentityChangeReason.Rebrand,
        _ => IdentityChangeReason.Unspecified
    };
}
