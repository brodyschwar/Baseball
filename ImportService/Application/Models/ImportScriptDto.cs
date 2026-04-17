namespace ImportService.Application.Models;

public record ParameterDescriptorDto(
    string Name,
    string Type,
    bool Required,
    string Description,
    string? DefaultValue);

public record ImportScriptDto(
    string Id,
    string Name,
    string Description,
    IReadOnlyList<string> EntityTypes,
    IReadOnlyList<string> SupportedSources,
    IReadOnlyList<ParameterDescriptorDto> Parameters);
