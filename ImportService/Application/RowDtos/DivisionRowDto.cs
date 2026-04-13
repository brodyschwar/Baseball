namespace ImportService.Application.RowDtos;

public record DivisionRowDto(
    string ExternalId,
    string Name,
    string ConferenceExternalId,
    DateOnly EffectiveFrom) : IHasExternalId;
