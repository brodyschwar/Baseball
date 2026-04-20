using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Application.Models;
using ImportService.Domain.ImportScriptRun;

namespace ImportService.Application.Queries.GetImportScriptRun;

public class GetImportScriptRunQueryHandler(IImportScriptRunRepository runRepository)
    : IQueryHandler<GetImportScriptRunQuery, ImportScriptRunDto>
{
    public async Task<ErrorOr<ImportScriptRunDto>> HandleAsync(
        GetImportScriptRunQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await runRepository.GetByIdAsync(query.RunId, cancellationToken);
        if (result.IsError) return result.Errors;

        return MapToDto(result.Value);
    }

    internal static ImportScriptRunDto MapToDto(ImportScriptRun run) =>
        new(run.Id.Value,
            run.ScriptId,
            run.ScriptName,
            run.ParametersJson,
            run.ConflictMode.ToString(),
            run.FailureMode.ToString(),
            run.Status.ToString(),
            run.TotalItems,
            run.ProcessedItems,
            run.SucceededItems,
            run.FailedItems,
            run.CurrentStepIndex,
            run.StepResults.Select(s => new StepRunResultDto(
                s.StepIndex,
                s.StepName,
                s.Status.ToString(),
                s.ItemsProduced,
                s.Succeeded,
                s.Failed,
                s.ErrorMessage,
                s.StartedAt,
                s.CompletedAt)).ToList(),
            run.ErrorMessage,
            run.Summary,
            run.CreatedAt,
            run.StartedAt,
            run.CompletedAt,
            run.ItemsClearedAt);
}
