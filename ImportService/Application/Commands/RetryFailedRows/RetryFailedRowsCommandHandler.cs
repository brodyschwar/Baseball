using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Domain.Enums;

namespace ImportService.Application.Commands.RetryFailedRows;

public class RetryFailedRowsCommandHandler(
    IImportJobRepository jobRepository,
    IImportRowRepository rowRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<RetryFailedRowsCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        RetryFailedRowsCommand command,
        CancellationToken cancellationToken = default)
    {
        var jobResult = await jobRepository.GetByIdAsync(command.ImportJobId, cancellationToken);
        if (jobResult.IsError) return jobResult.Errors;
        var job = jobResult.Value;

        if (job.Status != ImportJobStatus.Failed)
            return Error.Validation(
                "Import.JobNotFailed",
                $"Job '{command.ImportJobId.Value}' is not in Failed status (current: {job.Status}).");

        var failedRows = await rowRepository.GetByJobIdAsync(
            command.ImportJobId, ImportRowStatus.Failed, cancellationToken);

        if (failedRows.Count == 0)
            return Result.Success;

        foreach (var row in failedRows)
        {
            row.ResetForRetry(timeProvider);
            job.RecordRowRetried();
            rowRepository.Update(row);
        }

        jobRepository.Update(job);

        var commitResult = await unitOfWork.CommitAsync(cancellationToken);
        return commitResult.IsError ? commitResult.Errors : Result.Success;
    }
}
