using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;

namespace ImportService.Infrastructure.Abstractions;

/// <summary>
/// Write-side context used by repositories. Exposes tracked <see cref="DbSet{T}"/>
/// instances so the change tracker sees INSERT/UPDATE/DELETE operations.
/// </summary>
public interface IImportWriteDbContext
{
    DbSet<ImportJobPersistenceModel> ImportJobs { get; }
    DbSet<ImportRowPersistenceModel> ImportRows { get; }
    DbSet<ImportScriptRunPersistenceModel> ImportScriptRuns { get; }
    DbSet<ImportScriptRunItemPersistenceModel> ImportScriptRunItems { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
