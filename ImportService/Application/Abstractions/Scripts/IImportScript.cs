using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;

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

    /// <summary>
    /// Constructs the <see cref="ScriptExecutionContext"/> for a run.
    /// The default implementation returns a base context with raw string parameters.
    /// Scripts that implement <see cref="IImportScript{TParams}"/> override this via a
    /// default interface method to return a <see cref="ScriptExecutionContext{TParams}"/>.
    /// </summary>
    ScriptExecutionContext CreateContext(
        ImportScriptRunId runId,
        IReadOnlyDictionary<string, string> rawParameters,
        ScriptRunConfiguration configuration,
        ScriptDataBag bag,
        IRunProgressReporter reporter)
        => new ScriptExecutionContext(runId, rawParameters, configuration, bag, reporter);
}

/// <summary>
/// Strongly-typed script variant. Scripts implement this interface and declare their
/// parameters as a <typeparamref name="TParams"/> record. Steps receive a
/// <see cref="ScriptExecutionContext{TParams}"/> and access parameters without string parsing.
/// </summary>
public interface IImportScript<TParams> : IImportScript where TParams : ScriptParameters
{
    /// <summary>
    /// Parses the raw string parameter dictionary into the strongly-typed record.
    /// Called once per run, after validation, before any step executes.
    /// </summary>
    TParams ParseParameters(IReadOnlyDictionary<string, string> raw);

    /// <summary>Builds steps that receive the strongly-typed context.</summary>
    IReadOnlyList<IScriptStep<TParams>> BuildTypedSteps(IServiceProvider scope);

    // Default implementations bridge the non-generic interface used by the runner.

    IReadOnlyList<IScriptStep> IImportScript.BuildSteps(IServiceProvider scope)
        => BuildTypedSteps(scope).Cast<IScriptStep>().ToList();

    ScriptExecutionContext IImportScript.CreateContext(
        ImportScriptRunId runId,
        IReadOnlyDictionary<string, string> rawParameters,
        ScriptRunConfiguration configuration,
        ScriptDataBag bag,
        IRunProgressReporter reporter)
        => new ScriptExecutionContext<TParams>(
            runId,
            ParseParameters(rawParameters),
            rawParameters,
            configuration,
            bag,
            reporter);
}
