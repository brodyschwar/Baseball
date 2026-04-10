using ImportService.Domain.ImportJob;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Repositories;

public interface IImportJobRepository : IRepository<ImportJob, ImportJobId>
{
}
