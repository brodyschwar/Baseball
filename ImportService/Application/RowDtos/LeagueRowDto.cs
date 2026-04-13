namespace ImportService.Application.RowDtos;

public record LeagueRowDto(
    string ExternalId,
    string Name,
    string Abbreviation) : IHasExternalId;
