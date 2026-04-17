using ErrorOr;
using ImportService.Application;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using DomainImportRow = ImportService.Domain.ImportRow.ImportRow;

namespace ImportService.Infrastructure.Persistence.Mappers;

public sealed class ImportRowMapper : IMapper<DomainImportRow, ImportRowPersistenceModel>
{
    public ErrorOr<Success> Map(DomainImportRow aggregate, ImportRowPersistenceModel model)
    {
        model.Id             = aggregate.Id.Value;
        model.ImportJobId    = aggregate.ImportJobId.Value;
        model.EntityType     = aggregate.EntityType.ToString();
        model.Source         = aggregate.Source.ToString();
        model.ExternalId     = aggregate.ExternalId;
        model.RawPayload     = aggregate.RawPayload;
        model.ResolvedAction = aggregate.ResolvedAction;
        model.Status         = aggregate.Status.ToString();
        model.ErrorMessage   = aggregate.ErrorMessage;
        model.ProcessedAt    = aggregate.ProcessedAt;
        model.Priority       = ImportPriority.For(aggregate.EntityType);
        model.CreatedAt      = aggregate.CreatedAt;

        return Result.Success;
    }
}
