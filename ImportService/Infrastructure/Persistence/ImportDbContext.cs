using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Models;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;

namespace ImportService.Infrastructure.Persistence;

public class ImportDbContext(DbContextOptions<ImportDbContext> options)
    : DbContext(options), IImportDbContext, IImportDbQueryContext, IImportWriteDbContext
{
    public DbSet<ImportJobPersistenceModel> ImportJobs { get; set; } = null!;
    public DbSet<ImportRowPersistenceModel> ImportRows { get; set; } = null!;
    public DbSet<ImportScriptRunPersistenceModel> ImportScriptRuns { get; set; } = null!;

    // ── IImportDbQueryContext (read-only, AsNoTracking projections) ────────────
    IQueryable<ImportJobDto> IImportDbQueryContext.ImportJobs =>
        ImportJobs.AsNoTracking().Select(j => new ImportJobDto(
            j.Id,
            j.FileName,
            j.EntityType,
            j.Source,
            j.ConflictMode,
            j.FailureMode,
            j.Status,
            j.AllOrNothing,
            j.TotalRows,
            j.SucceededRows,
            j.FailedRows,
            j.CreatedAt,
            j.CompletedAt));

    IQueryable<ImportRowDto> IImportDbQueryContext.ImportRows =>
        ImportRows.AsNoTracking().Select(r => new ImportRowDto(
            r.Id,
            r.ImportJobId,
            r.EntityType,
            r.Source,
            r.ExternalId,
            r.ResolvedAction,
            r.Status,
            r.ErrorMessage,
            r.ProcessedAt));

    public Task<ImportJobDto?> GetJobByIdAsync(Guid id, CancellationToken ct) =>
        ImportJobs.AsNoTracking()
            .Where(j => j.Id == id)
            .Select(j => new ImportJobDto(
                j.Id, j.FileName, j.EntityType, j.Source,
                j.ConflictMode, j.FailureMode, j.Status,
                j.AllOrNothing, j.TotalRows, j.SucceededRows, j.FailedRows,
                j.CreatedAt, j.CompletedAt))
            .FirstOrDefaultAsync(ct);

    public Task<List<Guid>> GetPendingAllOrNothingJobIdsAsync(CancellationToken ct) =>
        ImportJobs.AsNoTracking()
            .Where(j => j.Status == "Pending" && j.AllOrNothing)
            .Select(j => j.Id)
            .ToListAsync(ct);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ImportDbContext).Assembly);
    }
}
