using StadiumService.Domain.Enums;
using DomainVo = StadiumService.Domain.ValueObjects;
using Proto = Baseball.Contracts.Stadium.V1;

namespace StadiumService.Presentation.Extensions;

/// <summary>
/// Stateless conversions between proto wire types and domain / persistence types.
/// </summary>
public static class ProtoConverters
{
    // ── Date ──────────────────────────────────────────────────────────────────
    /// <summary>A proto Date with year/month/day == 0 is treated as unset.</summary>
    public static bool IsUnset(this Proto.Date? date) =>
        date is null or { Year: 0, Month: 0, Day: 0 };

    public static DateOnly ToDateOnly(this Proto.Date date) =>
        new(date.Year, date.Month, date.Day);

    public static DateOnly? ToDateOnlyOrNull(this Proto.Date? date) =>
        date.IsUnset() ? null : date!.ToDateOnly();

    public static Proto.Date ToProtoDate(this DateOnly date) =>
        new() { Year = date.Year, Month = date.Month, Day = date.Day };

    public static Proto.Date? ToProtoDateOrNull(this DateOnly? date) =>
        date is { } d ? d.ToProtoDate() : null;

    // ── Location ──────────────────────────────────────────────────────────────
    public static DomainVo.Location ToDomain(this Proto.Location proto) =>
        string.IsNullOrEmpty(proto.State)
            ? DomainVo.Location.WithoutState(proto.City, proto.Country)
            : DomainVo.Location.WithState(proto.City, proto.State, proto.Country);

    public static Proto.Location ToProto(this DomainVo.Location loc) =>
        new()
        {
            City    = loc.City,
            State   = loc.State ?? string.Empty,
            Country = loc.Country
        };

    // ── FieldDimensions ───────────────────────────────────────────────────────
    /// <summary>
    /// Proto3 convention: <c>left_center == 0</c> and <c>right_center == 0</c>
    /// mean "not recorded". The required fields are always present when the
    /// message is non-null.
    /// </summary>
    public static DomainVo.FieldDimensions ToDomain(this Proto.FieldDimensions proto) =>
        new(
            leftField:   proto.LeftField,
            center:      proto.Center,
            rightField:  proto.RightField,
            leftCenter:  proto.LeftCenter == 0 ? null : proto.LeftCenter,
            rightCenter: proto.RightCenter == 0 ? null : proto.RightCenter);

    public static Proto.FieldDimensions ToProto(this DomainVo.FieldDimensions dims) =>
        new()
        {
            LeftField   = dims.LeftField,
            Center      = dims.Center,
            RightField  = dims.RightField,
            LeftCenter  = dims.LeftCenter ?? 0,
            RightCenter = dims.RightCenter ?? 0,
        };

    // ── Enums ─────────────────────────────────────────────────────────────────
    public static RoofType ToDomain(this Proto.StadiumType proto) => proto switch
    {
        Proto.StadiumType.OpenAir         => RoofType.OpenAir,
        Proto.StadiumType.FixedRoof       => RoofType.FixedRoof,
        Proto.StadiumType.RetractableRoof => RoofType.RetractableRoof,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified stadium type.")
    };

    public static Proto.StadiumType ToProto(this RoofType domain) => domain switch
    {
        RoofType.OpenAir         => Proto.StadiumType.OpenAir,
        RoofType.FixedRoof       => Proto.StadiumType.FixedRoof,
        RoofType.RetractableRoof => Proto.StadiumType.RetractableRoof,
        _ => Proto.StadiumType.Unspecified
    };

    public static StadiumOrientation ToDomain(this Proto.StadiumOrientation proto) => proto switch
    {
        Proto.StadiumOrientation.Unspecified => StadiumOrientation.Unspecified,
        Proto.StadiumOrientation.N  => StadiumOrientation.N,
        Proto.StadiumOrientation.Ne => StadiumOrientation.NE,
        Proto.StadiumOrientation.E  => StadiumOrientation.E,
        Proto.StadiumOrientation.Se => StadiumOrientation.SE,
        Proto.StadiumOrientation.S  => StadiumOrientation.S,
        Proto.StadiumOrientation.Sw => StadiumOrientation.SW,
        Proto.StadiumOrientation.W  => StadiumOrientation.W,
        Proto.StadiumOrientation.Nw => StadiumOrientation.NW,
        _ => StadiumOrientation.Unspecified
    };

    public static Proto.StadiumOrientation ToProto(this StadiumOrientation domain) => domain switch
    {
        StadiumOrientation.Unspecified => Proto.StadiumOrientation.Unspecified,
        StadiumOrientation.N  => Proto.StadiumOrientation.N,
        StadiumOrientation.NE => Proto.StadiumOrientation.Ne,
        StadiumOrientation.E  => Proto.StadiumOrientation.E,
        StadiumOrientation.SE => Proto.StadiumOrientation.Se,
        StadiumOrientation.S  => Proto.StadiumOrientation.S,
        StadiumOrientation.SW => Proto.StadiumOrientation.Sw,
        StadiumOrientation.W  => Proto.StadiumOrientation.W,
        StadiumOrientation.NW => Proto.StadiumOrientation.Nw,
        _ => Proto.StadiumOrientation.Unspecified
    };

    public static PlayingSurfaceType ToDomain(this Proto.PlayingSurfaceType proto) => proto switch
    {
        Proto.PlayingSurfaceType.NaturalGrass   => PlayingSurfaceType.NaturalGrass,
        Proto.PlayingSurfaceType.ArtificialTurf => PlayingSurfaceType.ArtificialTurf,
        Proto.PlayingSurfaceType.Hybrid         => PlayingSurfaceType.Hybrid,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified playing surface type.")
    };

    public static Proto.PlayingSurfaceType ToProto(this PlayingSurfaceType domain) => domain switch
    {
        PlayingSurfaceType.NaturalGrass   => Proto.PlayingSurfaceType.NaturalGrass,
        PlayingSurfaceType.ArtificialTurf => Proto.PlayingSurfaceType.ArtificialTurf,
        PlayingSurfaceType.Hybrid         => Proto.PlayingSurfaceType.Hybrid,
        _ => Proto.PlayingSurfaceType.Unspecified
    };

    public static StadiumExternalIdSource ToDomain(this Proto.StadiumExternalIdSource proto) => proto switch
    {
        Proto.StadiumExternalIdSource.MlbStatsApi  => StadiumExternalIdSource.MlbStatsApi,
        Proto.StadiumExternalIdSource.Retrosheet   => StadiumExternalIdSource.Retrosheet,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified stadium external id source.")
    };

    public static Proto.StadiumExternalIdSource ToProto(this StadiumExternalIdSource domain) => domain switch
    {
        StadiumExternalIdSource.MlbStatsApi => Proto.StadiumExternalIdSource.MlbStatsApi,
        StadiumExternalIdSource.Retrosheet  => Proto.StadiumExternalIdSource.Retrosheet,
        _ => Proto.StadiumExternalIdSource.Unspecified
    };

}
