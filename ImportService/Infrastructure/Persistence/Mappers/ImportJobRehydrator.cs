using ErrorOr;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using DomainImportJob = ImportService.Domain.ImportJob.ImportJob;

namespace ImportService.Infrastructure.Persistence.Mappers;

public sealed class ImportJobRehydrator : IRehydrator<ImportJobPersistenceModel, DomainImportJob>
{
    public ErrorOr<DomainImportJob> Rehydrate(ImportJobPersistenceModel model)
    {
        if (!Enum.TryParse<EntityType>(model.EntityType, out var entityType))
            return Error.Failure("Rehydration.InvalidEntityType", $"Unknown EntityType: '{model.EntityType}'.");

        if (!Enum.TryParse<ImportSource>(model.Source, out var source))
            return Error.Failure("Rehydration.InvalidSource", $"Unknown ImportSource: '{model.Source}'.");

        if (!Enum.TryParse<ImportJobStatus>(model.Status, out var status))
            return Error.Failure("Rehydration.InvalidStatus", $"Unknown ImportJobStatus: '{model.Status}'.");

        return DomainImportJob.Rehydrate(
            id:           ImportJobId.From(model.Id),
            fileName:     model.FileName,
            entityType:   entityType,
            source:       source,
            status:       status,
            allOrNothing: model.AllOrNothing,
            totalRows:    model.TotalRows,
            succeededRows: model.SucceededRows,
            failedRows:   model.FailedRows,
            createdAt:    model.CreatedAt,
            completedAt:  model.CompletedAt);
    }
}
