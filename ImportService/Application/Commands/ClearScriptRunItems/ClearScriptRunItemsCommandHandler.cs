using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;

namespace ImportService.Application.Commands.ClearScriptRunItems;

public class ClearScriptRunItemsCommandHandler(
    IImportScriptRunRepository runRepository,
    IImportScriptRunItemRepository itemRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<ClearScriptRunItemsCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        ClearScriptRunItemsCommand command,
        CancellationToken cancellationToken = default)
    {
        var runResult = await runRepository.GetByIdAsync(command.RunId, cancellationToken);
        if (runResult.IsError) return runResult.Errors;
        var run = runResult.Value;

        // Bulk delete — executes immediately, outside the EF change tracker.
        await itemRepository.ClearAsync(command.RunId.Value, command.Succeeded, cancellationToken);

        // Record that items were cleared on the run aggregate.
        run.MarkItemsCleared(timeProvider.GetUtcNow());
        runRepository.Update(run);

        var commitResult = await unitOfWork.CommitAsync(cancellationToken);
        return commitResult.IsError ? commitResult.Errors : Result.Success;
    }
}
