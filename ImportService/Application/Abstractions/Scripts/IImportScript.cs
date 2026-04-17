using ImportService.Domain.Enums;

namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// Defines a named, parameterised import script. Implemented as C# classes registered in DI.
/// Not persisted — adding a new script is a code deployment.
/// </summary>
public interface IImportScript
{
    /// <summary>Stable slug used as the primary identifier. Example: "mlb-stadiums".</summary>
    string Id { get; }

    string Name { get; }
    string Description { get; }

    IReadOnlyList<EntityType> EntityTypes { get; }
    IReadOnlyList<ImportSource> SupportedSources { get; }
    IReadOnlyList<ParameterDescriptor> Parameters { get; }

    /// <summary>
    /// Constructs the ordered list of steps for this script.
    /// Called once per run, with a scoped <see cref="IServiceProvider"/>.
    /// </summary>
    IReadOnlyList<IScriptStep> BuildSteps(IServiceProvider scope);
}
