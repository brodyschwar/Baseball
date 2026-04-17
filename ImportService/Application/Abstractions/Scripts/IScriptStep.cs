namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// A single composable unit of work within an <see cref="IImportScript"/>.
/// Steps are executed in declared order and share data through
/// <see cref="ScriptExecutionContext.Bag"/>.
/// </summary>
public interface IScriptStep
{
    string Name { get; }
    Task ExecuteAsync(ScriptExecutionContext context, CancellationToken ct);
}
