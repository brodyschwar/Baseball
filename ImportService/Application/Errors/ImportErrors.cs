using ErrorOr;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Errors;

public static class ImportErrors
{
    public static Error JobNotFound(ImportJobId id) =>
        Error.NotFound("ImportJob.NotFound", $"Import job '{id.Value}' was not found.");

    public static Error RowNotFound(ImportRowId id) =>
        Error.NotFound("ImportRow.NotFound", $"Import row '{id.Value}' was not found.");

    public static Error ScriptNotFound(string scriptId) =>
        Error.Validation("ImportScript.NotFound", $"No script is registered with id '{scriptId}'.");

    public static Error ScriptRunNotFound(ImportScriptRunId id) =>
        Error.NotFound("ImportScriptRun.NotFound", $"Import script run '{id.Value}' was not found.");
}
