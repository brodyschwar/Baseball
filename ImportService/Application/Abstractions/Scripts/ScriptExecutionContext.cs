using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// Shared context passed to each <see cref="IScriptStep"/> during execution.
/// Provides access to run identity, parameters, configuration, inter-step data,
/// and the progress reporter.
/// </summary>
public sealed class ScriptExecutionContext
{
    public ImportScriptRunId RunId { get; }
    public IReadOnlyDictionary<string, string> Parameters { get; }
    public ScriptRunConfiguration Configuration { get; }
    public ScriptDataBag Bag { get; }
    public IRunProgressReporter Progress { get; }

    public ScriptExecutionContext(
        ImportScriptRunId runId,
        IReadOnlyDictionary<string, string> parameters,
        ScriptRunConfiguration configuration,
        ScriptDataBag bag,
        IRunProgressReporter progress)
    {
        RunId = runId;
        Parameters = parameters;
        Configuration = configuration;
        Bag = bag;
        Progress = progress;
    }
}
