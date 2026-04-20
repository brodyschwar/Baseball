using System.Text.Json;
using System.Text.Json.Serialization;
using ErrorOr;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportScriptRun;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;

namespace ImportService.Infrastructure.Persistence.Mappers;

public sealed class ImportScriptRunMapper : IMapper<ImportScriptRun, ImportScriptRunPersistenceModel>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ErrorOr<Success> Map(ImportScriptRun aggregate, ImportScriptRunPersistenceModel model)
    {
        model.Id                = aggregate.Id.Value;
        model.ScriptId          = aggregate.ScriptId;
        model.ScriptName        = aggregate.ScriptName;
        model.ParametersJson    = aggregate.ParametersJson;
        model.ConflictMode      = aggregate.ConflictMode.ToString();
        model.FailureMode       = aggregate.FailureMode.ToString();
        model.Status            = aggregate.Status.ToString();
        model.TotalItems        = aggregate.TotalItems;
        model.ProcessedItems    = aggregate.ProcessedItems;
        model.SucceededItems    = aggregate.SucceededItems;
        model.FailedItems       = aggregate.FailedItems;
        model.CurrentStepIndex  = aggregate.CurrentStepIndex;
        model.StepResultsJson   = JsonSerializer.Serialize(
            aggregate.StepResults.Select(s => new StepRunResultSerializable(
                s.StepIndex, s.StepName, s.StartedAt, s.CompletedAt,
                s.Status.ToString(), s.ItemsProduced, s.Succeeded, s.Failed, s.ErrorMessage)),
            JsonOptions);
        model.ErrorMessage      = aggregate.ErrorMessage;
        model.Summary           = aggregate.Summary;
        model.CreatedAt         = aggregate.CreatedAt;
        model.StartedAt         = aggregate.StartedAt;
        model.CompletedAt       = aggregate.CompletedAt;
        model.ItemsClearedAt    = aggregate.ItemsClearedAt;

        return Result.Success;
    }
}
