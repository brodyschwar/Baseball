using System.Text.Json;
using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Application.Errors;
using ImportService.Domain.ImportScriptRun;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Commands.InvokeImportScript;

public class InvokeImportScriptCommandHandler(
    IImportScriptRegistry registry,
    IParameterValidator parameterValidator,
    IImportScriptRunRepository runRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<InvokeImportScriptCommand, ImportScriptRunId>
{
    public async Task<ErrorOr<ImportScriptRunId>> HandleAsync(
        InvokeImportScriptCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!registry.TryGet(command.ScriptId, out var script) || script is null)
            return ImportErrors.ScriptNotFound(command.ScriptId);

        var validationErrors = parameterValidator.Validate(script, command.Parameters);
        if (validationErrors.Count > 0)
        {
            var message = string.Join("; ", validationErrors.Select(e => $"{e.ParameterName}: {e.Message}"));
            return Error.Validation("ImportScript.InvalidParameters", message);
        }

        var parametersJson = JsonSerializer.Serialize(command.Parameters);

        var run = ImportScriptRun.Create(
            script.Id,
            script.Name,
            parametersJson,
            command.Configuration.ConflictMode,
            command.Configuration.FailureMode,
            timeProvider);

        var addResult = await runRepository.AddAsync(run, cancellationToken);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return run.Id;
    }
}
