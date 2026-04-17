namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// Base type for all strongly-typed script parameter records.
/// Each <see cref="IImportScript{TParams}"/> declares a concrete subtype.
/// </summary>
public abstract record ScriptParameters;
