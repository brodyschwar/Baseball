namespace ImportService.Application.Abstractions.Scripts;

public record ParameterValidationError(string ParameterName, string Message);

/// <summary>
/// Validates the supplied parameter dictionary against an <see cref="IImportScript"/>'s
/// declared <see cref="ParameterDescriptor"/> list.
/// </summary>
public interface IParameterValidator
{
    IReadOnlyList<ParameterValidationError> Validate(
        IImportScript script,
        IReadOnlyDictionary<string, string> parameters);
}
