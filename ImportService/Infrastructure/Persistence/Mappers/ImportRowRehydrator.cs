using ErrorOr;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using DomainImportRow = ImportService.Domain.ImportRow.ImportRow;

namespace ImportService.Infrastructure.Persistence.Mappers;

public sealed class ImportRowRehydrator : IRehydrator<ImportRowPersistenceModel, DomainImportRow>
{
    public ErrorOr<DomainImportRow> Rehydrate(ImportRowPersistenceModel model)
    {
        if (!Enum.TryParse<EntityType>(model.EntityType, out var entityType))
            return Error.Failure("Rehydration.InvalidEntityType", $"Unknown EntityType: '{model.EntityType}'.");

        if (!Enum.TryParse<ImportSource>(model.Source, out var source))
            return Error.Failure("Rehydration.InvalidSource", $"Unknown ImportSource: '{model.Source}'.");

        if (!Enum.TryParse<ImportRowStatus>(model.Status, out var status))
            return Error.Failure("Rehydration.InvalidStatus", $"Unknown ImportRowStatus: '{model.Status}'.");

        return DomainImportRow.Rehydrate(
            id:             ImportRowId.From(model.Id),
            importJobId:    ImportJobId.From(model.ImportJobId),
            entityType:     entityType,
            source:         source,
            externalId:     model.ExternalId,
            rawPayload:     model.RawPayload,
            resolvedAction: model.ResolvedAction,
            status:         status,
            errorMessage:   model.ErrorMessage,
            processedAt:    model.ProcessedAt,
            createdAt:      model.CreatedAt);
    }
}
