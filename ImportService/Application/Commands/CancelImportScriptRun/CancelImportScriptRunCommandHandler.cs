using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Domain.Enums;

namespace ImportService.Application.Commands.CancelImportScriptRun;

public class CancelImportScriptRunCommandHandler(
    IImportScriptRunRepository runRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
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

        run.MarkCancelled(timeProvider);
        runRepository.Update(run);

        var commitResult = await unitOfWork.CommitAsync(cancellationToken);
        return commitResult.IsError ? commitResult.Errors : Result.Success;
    }
}
