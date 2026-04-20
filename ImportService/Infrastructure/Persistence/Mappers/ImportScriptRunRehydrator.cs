using System.Text.Json;
using System.Text.Json.Serialization;
using ErrorOr;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportScriptRun;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;

namespace ImportService.Infrastructure.Persistence.Mappers;

public sealed class ImportScriptRunRehydrator : IRehydrator<ImportScriptRunPersistenceModel, ImportScriptRun>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ErrorOr<ImportScriptRun> Rehydrate(ImportScriptRunPersistenceModel model)
    {
        if (!Enum.TryParse<ConflictMode>(model.ConflictMode, out var conflictMode))
            return Error.Failure("Rehydration.InvalidConflictMode", $"Unknown ConflictMode: '{model.ConflictMode}'.");

        if (!Enum.TryParse<FailureMode>(model.FailureMode, out var failureMode))
            return Error.Failure("Rehydration.InvalidFailureMode", $"Unknown FailureMode: '{model.FailureMode}'.");

        if (!Enum.TryParse<ImportScriptRunStatus>(model.Status, out var status))
            return Error.Failure("Rehydration.InvalidStatus", $"Unknown ImportScriptRunStatus: '{model.Status}'.");

        List<StepRunResultSerializable> serializable;
        try
        {
            serializable = JsonSerializer.Deserialize<List<StepRunResultSerializable>>(
                model.StepResultsJson, JsonOptions) ?? [];
        }
        catch (JsonException ex)
        {
            return Error.Failure("Rehydration.InvalidStepResults", $"Could not deserialize step_results_json: {ex.Message}");
        }

        var stepResults = new List<StepRunResult>(serializable.Count);
        foreach (var s in serializable)
        {
            if (!Enum.TryParse<StepStatus>(s.Status, out var stepStatus))
                return Error.Failure("Rehydration.InvalidStepStatus", $"Unknown StepStatus: '{s.Status}'.");
            stepResults.Add(new StepRunResult(
                s.StepIndex, s.StepName, s.StartedAt, s.CompletedAt,
                stepStatus, s.ItemsProduced, s.Succeeded, s.Failed, s.ErrorMessage));
        }

        return ImportScriptRun.Rehydrate(
            id:               ImportScriptRunId.From(model.Id),
            scriptId:         model.ScriptId,
            scriptName:       model.ScriptName,
            parametersJson:   model.ParametersJson,
            conflictMode:     conflictMode,
            failureMode:      failureMode,
            status:           status,
            totalItems:       model.TotalItems,
            processedItems:   model.ProcessedItems,
            succeededItems:   model.SucceededItems,
            failedItems:      model.FailedItems,
            currentStepIndex: model.CurrentStepIndex,
            stepResults:      stepResults,
            errorMessage:     model.ErrorMessage,
            summary:          model.Summary,
            createdAt:        model.CreatedAt,
            startedAt:        model.StartedAt,
            completedAt:      model.CompletedAt,
            itemsClearedAt:   model.ItemsClearedAt);
    }
}
