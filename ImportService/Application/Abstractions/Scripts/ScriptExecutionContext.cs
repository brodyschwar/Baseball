using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// Shared context passed to each <see cref="IScriptStep"/> during execution.
/// Provides access to run identity, raw parameters, configuration, inter-step data,
/// and the progress reporter.
/// </summary>
public class ScriptExecutionContext
{
    public ImportScriptRunId RunId { get; }

    /// <summary>
    /// Raw string parameters as stored in the database.
    /// Typed scripts expose parameters as <see cref="ScriptExecutionContext{TParams}.Parameters"/> instead.
    /// </summary>
    public IReadOnlyDictionary<string, string> RawParameters { get; }

    public ScriptRunConfiguration Configuration { get; }
    public ScriptDataBag Bag { get; }
    public IRunProgressReporter Progress { get; }

    public ScriptExecutionContext(
        ImportScriptRunId runId,
        IReadOnlyDictionary<string, string> rawParameters,
        ScriptRunConfiguration configuration,
        ScriptDataBag bag,
        IRunProgressReporter progress)
    {
        RunId = runId;
        RawParameters = rawParameters;
        Configuration = configuration;
        Bag = bag;
        Progress = progress;
    }
}

/// <summary>
/// Strongly-typed variant of <see cref="ScriptExecutionContext"/> produced by
/// <see cref="IImportScript{TParams}"/>. Steps access <see cref="Parameters"/> as
/// <typeparamref name="TParams"/> without string parsing.
/// </summary>
public sealed class ScriptExecutionContext<TParams> : ScriptExecutionContext
    where TParams : ScriptParameters
{
    /// <summary>Typed parameters parsed from <see cref="ScriptExecutionContext.RawParameters"/>.</summary>
    public TParams Parameters { get; }

    public ScriptExecutionContext(
        ImportScriptRunId runId,
        TParams parameters,
        IReadOnlyDictionary<string, string> rawParameters,
        ScriptRunConfiguration configuration,
        ScriptDataBag bag,
        IRunProgressReporter progress)
        : base(runId, rawParameters, configuration, bag, progress)
    {
        Parameters = parameters;
    }
}
