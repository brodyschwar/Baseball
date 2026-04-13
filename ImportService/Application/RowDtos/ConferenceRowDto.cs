namespace ImportService.Application.RowDtos;

public record ConferenceRowDto(
    string ExternalId,
    string Name,
    string LeagueExternalId,
    DateOnly EffectiveFrom) : IHasExternalId;
