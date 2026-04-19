using ImportService.Application.Abstractions.Scripts;

namespace ImportService.Infrastructure.Scripts.Definitions.SeamheadsStadium;

public record SeamheadsStadiumParams(
    string ParksFilePath,
    string ParkConfigFilePath,
    string DefaultCountry,
    string DefaultSurface,
    string DefaultRoofType) : ScriptParameters;
