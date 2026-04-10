using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Domain.ImportJob;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;

namespace ImportService.Infrastructure.Repositories;

public sealed class ImportJobRepository(
    IImportWriteDbContext _dbContext,
    IMapper<ImportJob, ImportJobPersistenceModel> _mapper,
    IRehydrator<ImportJobPersistenceModel, ImportJob> _rehydrator)
    : SynchronizedRepository<ImportJob, ImportJobId, ImportJobPersistenceModel>(
        _mapper,
        _rehydrator,
        id => new ImportJobPersistenceModel { Id = id.Value }),
      IImportJobRepository
{
    protected override async Task<ErrorOr<ImportJobPersistenceModel>> GetPersistenceModelAsync(
        ImportJobId id, CancellationToken cancellationToken)
    {
        var model = await _dbContext.ImportJobs
            .FirstOrDefaultAsync(j => j.Id == id.Value, cancellationToken);

        return model is null
            ? ImportErrors.JobNotFound(id)
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(ImportJobPersistenceModel model)
    {
        _dbContext.ImportJobs.Add(model);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(ImportJobPersistenceModel model)
    {
        // Already tracked by EF from GetPersistenceModelAsync.
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(ImportJobPersistenceModel stub)
    {
        _dbContext.ImportJobs.Attach(stub);
        _dbContext.ImportJobs.Remove(stub);
        return Result.Success;
    }
}
