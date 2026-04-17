namespace ImportService.Application.Abstractions.Scripts;

public enum ParameterType { Integer, String, Date, Boolean }

public record ParameterDescriptor(
    string Name,
    ParameterType Type,
    bool Required,
    string Description,
    string? DefaultValue = null);
