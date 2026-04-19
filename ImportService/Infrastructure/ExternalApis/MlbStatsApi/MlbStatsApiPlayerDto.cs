using System.Text.Json.Serialization;

namespace ImportService.Infrastructure.ExternalApis.MlbStatsApi;

public sealed record MlbStatsApiPlayerDto(
    [property: JsonPropertyName("id")]                 int               Id,
    [property: JsonPropertyName("firstName")]          string            FirstName,
    [property: JsonPropertyName("lastName")]           string            LastName,
    [property: JsonPropertyName("middleName")]         string?           MiddleName,
    [property: JsonPropertyName("birthDate")]          string?           BirthDate,
    [property: JsonPropertyName("birthCity")]          string?           BirthCity,
    [property: JsonPropertyName("birthStateProvince")] string?           BirthStateProvince,
    [property: JsonPropertyName("birthCountry")]       string?           BirthCountry,
    [property: JsonPropertyName("height")]             string?           Height,
    [property: JsonPropertyName("active")]             bool              Active,
    [property: JsonPropertyName("mlbDebutDate")]       string?           MlbDebutDate,
    [property: JsonPropertyName("batSide")]            MlbHandednessDto? BatSide,
    [property: JsonPropertyName("pitchHand")]          MlbHandednessDto? PitchHand
);

public sealed record MlbHandednessDto(
    [property: JsonPropertyName("code")] string Code
);
