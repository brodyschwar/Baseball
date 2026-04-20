using ImportService.Application.Abstractions.Parsing;

namespace ImportService.Application.RowDtos;

public record TeamRowDto(
    string ExternalId,
    string? City,
    string Nickname,
    string Abbreviation,
    int EffectiveFromYear,
    int EffectiveFromMonth,
    int EffectiveFromDay,
    string? MlbStatsApiId,
    string? RetrosheetId) : IHasExternalId;
