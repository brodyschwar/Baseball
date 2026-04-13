using ErrorOr;
using ImportService.Application;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ImportService.Infrastructure.Repositories;

public sealed class ImportRowRepository
    : SynchronizedRepository<ImportRow, ImportRowId, ImportRowPersistenceModel>,
      IImportRowRepository
{
    private readonly IImportWriteDbContext _dbContext;
    private readonly IRehydrator<ImportRowPersistenceModel, ImportRow> _rehydrator;
    private readonly ILogger<ImportRowRepository> _logger;

    public ImportRowRepository(
        IImportWriteDbContext dbContext,
        IMapper<ImportRow, ImportRowPersistenceModel> mapper,
        IRehydrator<ImportRowPersistenceModel, ImportRow> rehydrator,
        ILogger<ImportRowRepository> logger)
        : base(mapper, rehydrator, id => new ImportRowPersistenceModel { Id = id.Value })
    {
        _dbContext = dbContext;
        _rehydrator = rehydrator;
        _logger = logger;
    }

    protected override async Task<ErrorOr<ImportRowPersistenceModel>> GetPersistenceModelAsync(
        ImportRowId id, CancellationToken cancellationToken)
    {
        var model = await _dbContext.ImportRows
            .FirstOrDefaultAsync(r => r.Id == id.Value, cancellationToken);

        return model is null
            ? ImportErrors.RowNotFound(id)
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(ImportRowPersistenceModel model)
    {
        _dbContext.ImportRows.Add(model);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(ImportRowPersistenceModel model)
    {
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(ImportRowPersistenceModel stub)
    {
        _dbContext.ImportRows.Attach(stub);
        _dbContext.ImportRows.Remove(stub);
        return Result.Success;
    }

    public async Task<ErrorOr<Success>> AddRangeAsync(
        IEnumerable<ImportRow> rows,
        CancellationToken cancellationToken = default)
    {
        foreach (var row in rows)
        {
            var result = await AddAsync(row, cancellationToken);
            if (result.IsError) return result.Errors;
        }
        return Result.Success;
    }

    public async Task<IReadOnlyList<ImportRow>> GetByJobIdAsync(
        ImportJobId jobId,
        ImportRowStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ImportRows.Where(r => r.ImportJobId == jobId.Value);

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value.ToString());

        var models = await query.ToListAsync(cancellationToken);
        return RehydrateAndTrack(models);
    }

    public async Task<IReadOnlyList<ImportRow>> GetPendingBatchAsync(
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        // Only pick up rows from jobs that are in Processing status.
        var processingJobIds = await _dbContext.ImportJobs
            .Where(j => j.Status == ImportJobStatus.Processing.ToString())
            .Select(j => j.Id)
            .ToListAsync(cancellationToken);

        if (processingJobIds.Count == 0)
            return [];

        // Find the minimum priority that still has any Pending or Processing rows.
        var minPriority = await _dbContext.ImportRows
            .Where(r => processingJobIds.Contains(r.ImportJobId) &&
                        (r.Status == ImportRowStatus.Pending.ToString() ||
                         r.Status == ImportRowStatus.Processing.ToString()))
            .MinAsync(r => (int?)r.Priority, cancellationToken);

        if (minPriority is null)
            return [];

        // Block forward progress if any Failed rows exist at a lower priority than the
        // current batch target. Per spec: failed lower-priority rows must be retried or
        // deliberately skipped before higher-priority rows are dispatched.
        var blockedByFailures = await _dbContext.ImportRows
            .AnyAsync(r => processingJobIds.Contains(r.ImportJobId) &&
                           r.Status == ImportRowStatus.Failed.ToString() &&
                           r.Priority < minPriority.Value,
                     cancellationToken);

        if (blockedByFailures)
            return [];

        // Return Pending rows at the minimum unblocked priority only.
        var models = await _dbContext.ImportRows
            .Where(r => processingJobIds.Contains(r.ImportJobId) &&
                        r.Status == ImportRowStatus.Pending.ToString() &&
                        r.Priority == minPriority.Value)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)   // stable secondary sort (no CreatedAt on row)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        return RehydrateAndTrack(models);
    }

    public async Task<IReadOnlyList<ImportRow>> GetAllPendingForJobAsync(
        ImportJobId jobId,
        CancellationToken cancellationToken = default)
    {
        var models = await _dbContext.ImportRows
            .Where(r => r.ImportJobId == jobId.Value &&
                        r.Status == ImportRowStatus.Pending.ToString())
            .ToListAsync(cancellationToken);

        return RehydrateAndTrack(models);
    }

    private List<ImportRow> RehydrateAndTrack(List<ImportRowPersistenceModel> models)
    {
        var rows = new List<ImportRow>(models.Count);
        foreach (var model in models)
        {
            var result = _rehydrator.Rehydrate(model);
            if (result.IsError)
            {
                _logger.LogWarning(
                    "Failed to rehydrate ImportRow {RowId}: {Error}. Row will be skipped.",
                    model.Id,
                    result.FirstError.Description);
                continue;
            }
            var row = result.Value;
            TrackExisting(row.Id, row, model);
            rows.Add(row);
        }
        return rows;
    }
}
