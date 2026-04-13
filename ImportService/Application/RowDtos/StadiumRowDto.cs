using ImportService.Domain.Enums;

namespace ImportService.Application.RowDtos;

public record StadiumRowDto(
    string ExternalId,
    string Name,
    string City,
    string? State,
    string Country,
    DateOnly OpenedOn,
    DateOnly? ClosedOn,
    StadiumType Type,
    StadiumOrientation Orientation,
    PlayingSurfaceType PlayingSurface,
    int Elevation,
    int? Capacity,
    int? DimLeftField,
    int? DimLeftCenter,
    int? DimCenter,
    int? DimRightCenter,
    int? DimRightField,
    string? RetrosheetId,
    string? MlbStatsApiId) : IHasExternalId;
