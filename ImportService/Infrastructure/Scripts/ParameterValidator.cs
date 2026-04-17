using ImportService.Application.Abstractions.Scripts;

namespace ImportService.Infrastructure.Scripts;

/// <summary>
/// Validates a supplied parameter dictionary against an <see cref="IImportScript"/>'s
/// declared <see cref="ParameterDescriptor"/> list.
/// </summary>
public sealed class ParameterValidator : IParameterValidator
{
    public IReadOnlyList<ParameterValidationError> Validate(
        IImportScript script,
        IReadOnlyDictionary<string, string> parameters)
    {
        var errors = new List<ParameterValidationError>();

        foreach (var descriptor in script.Parameters)
        {
            parameters.TryGetValue(descriptor.Name, out var value);

            if (descriptor.Required && string.IsNullOrWhiteSpace(value))
            {
                errors.Add(new ParameterValidationError(
                    descriptor.Name,
                    $"Parameter '{descriptor.Name}' is required."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(value))
                continue;

            switch (descriptor.Type)
            {
                case ParameterType.Integer:
                    if (!int.TryParse(value, out _))
                        errors.Add(new ParameterValidationError(
                            descriptor.Name,
                            $"Parameter '{descriptor.Name}' must be an integer. Received: '{value}'."));
                    break;

                case ParameterType.Date:
                    if (!DateOnly.TryParse(value, out _))
                        errors.Add(new ParameterValidationError(
                            descriptor.Name,
                            $"Parameter '{descriptor.Name}' must be a valid date (yyyy-MM-dd). Received: '{value}'."));
                    break;

                case ParameterType.Boolean:
                    if (!bool.TryParse(value, out _))
                        errors.Add(new ParameterValidationError(
                            descriptor.Name,
                            $"Parameter '{descriptor.Name}' must be 'true' or 'false'. Received: '{value}'."));
                    break;

                case ParameterType.String:
                    // Any non-empty string is valid.
                    break;
            }
        }

        // Check for unrecognised parameters (warning-level; not a validation failure).
        // Unrecognised keys are silently ignored per CLAUDE.md.

        return errors;
    }
}
