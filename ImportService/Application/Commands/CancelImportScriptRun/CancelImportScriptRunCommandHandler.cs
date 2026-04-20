using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Application.Errors;
using ImportService.Domain.Enums;

namespace ImportService.Application.Commands.CancelImportScriptRun;

public class CancelImportScriptRunCommandHandler(
    IImportScriptRunRepository runRepository,
    IImportScriptCancellationRegistry cancellationRegistry)
    : ICommandHandler<CancelImportScriptRunCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        CancelImportScriptRunCommand command,
        CancellationToken cancellationToken = default)
    {
        var runResult = await runRepository.GetByIdAsync(command.RunId, cancellationToken);
        if (runResult.IsError) return runResult.Errors;
        var run = runResult.Value;

        if (run.Status != ImportScriptRunStatus.Running)
            return Error.Conflict(
                "ImportScriptRun.NotCancellable",
                $"Run '{command.RunId.Value}' cannot be cancelled (current status: {run.Status}). Only Running runs can be cancelled.");

        // Signal the runner's per-run CancellationTokenSource. The runner catches the
        // resulting OperationCanceledException, calls run.MarkCancelled(), and persists.
        // If TryCancel returns false the run just finished — treat as success (intent achieved).
        cancellationRegistry.TryCancel(command.RunId);
        return Result.Success;
    }
}
