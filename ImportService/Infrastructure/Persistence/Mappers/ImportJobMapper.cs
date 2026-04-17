using ErrorOr;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using DomainImportJob = ImportService.Domain.ImportJob.ImportJob;

namespace ImportService.Infrastructure.Persistence.Mappers;

public sealed class ImportJobMapper : IMapper<DomainImportJob, ImportJobPersistenceModel>
{
    public ErrorOr<Success> Map(DomainImportJob aggregate, ImportJobPersistenceModel model)
    {
        model.Id            = aggregate.Id.Value;
        model.FileName      = aggregate.FileName;
        model.EntityType    = aggregate.EntityType.ToString();
        model.Source        = aggregate.Source.ToString();
        model.ConflictMode  = aggregate.ConflictMode.ToString();
        model.FailureMode   = aggregate.FailureMode.ToString();
        model.Status        = aggregate.Status.ToString();
        model.AllOrNothing  = aggregate.AllOrNothing;
        model.TotalRows     = aggregate.TotalRows;
        model.SucceededRows = aggregate.SucceededRows;
        model.FailedRows    = aggregate.FailedRows;
        model.CreatedAt     = aggregate.CreatedAt;
        model.CompletedAt   = aggregate.CompletedAt;

        return Result.Success;
    }
}
