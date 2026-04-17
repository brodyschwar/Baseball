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

/// <summary>
/// Strongly-typed variant of <see cref="IScriptStep"/> for use with
/// <see cref="IImportScript{TParams}"/>. Steps declare their parameter type and receive a
/// <see cref="ScriptExecutionContext{TParams}"/> directly — no string parsing required.
/// The runner calls via the non-generic <see cref="IScriptStep"/> interface; the default
/// interface method casts the context before delegating.
/// </summary>
public interface IScriptStep<TParams> : IScriptStep where TParams : ScriptParameters
{
    Task ExecuteAsync(ScriptExecutionContext<TParams> context, CancellationToken ct);

    Task IScriptStep.ExecuteAsync(ScriptExecutionContext context, CancellationToken ct)
        => ExecuteAsync((ScriptExecutionContext<TParams>)context, ct);
}
