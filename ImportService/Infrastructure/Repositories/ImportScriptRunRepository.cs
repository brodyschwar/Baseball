using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportScriptRun;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ImportService.Infrastructure.Repositories;

public sealed class ImportScriptRunRepository
    : SynchronizedRepository<ImportScriptRun, ImportScriptRunId, ImportScriptRunPersistenceModel>,
      IImportScriptRunRepository
{
    private readonly IImportWriteDbContext _dbContext;
    private readonly IRehydrator<ImportScriptRunPersistenceModel, ImportScriptRun> _rehydrator;
    private readonly ILogger<ImportScriptRunRepository> _logger;

    public ImportScriptRunRepository(
        IImportWriteDbContext dbContext,
        IMapper<ImportScriptRun, ImportScriptRunPersistenceModel> mapper,
        IRehydrator<ImportScriptRunPersistenceModel, ImportScriptRun> rehydrator,
        ILogger<ImportScriptRunRepository> logger)
        : base(mapper, rehydrator, id => new ImportScriptRunPersistenceModel { Id = id.Value })
    {
        _dbContext = dbContext;
        _rehydrator = rehydrator;
        _logger = logger;
    }

    protected override async Task<ErrorOr<ImportScriptRunPersistenceModel>> GetPersistenceModelAsync(
        ImportScriptRunId id, CancellationToken cancellationToken)
    {
        var model = await _dbContext.ImportScriptRuns
            .FirstOrDefaultAsync(r => r.Id == id.Value, cancellationToken);

        return model is null
            ? ImportErrors.ScriptRunNotFound(id)
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(ImportScriptRunPersistenceModel model)
    {
        _dbContext.ImportScriptRuns.Add(model);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(ImportScriptRunPersistenceModel model)
    {
        // Already tracked by EF from GetPersistenceModelAsync.
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(ImportScriptRunPersistenceModel stub)
    {
        _dbContext.ImportScriptRuns.Attach(stub);
        _dbContext.ImportScriptRuns.Remove(stub);
        return Result.Success;
    }

    public async Task<ImportScriptRun?> GetNextPendingAsync(CancellationToken cancellationToken = default)
    {
        var model = await _dbContext.ImportScriptRuns
            .Where(r => r.Status == ImportScriptRunStatus.Pending.ToString())
            .OrderBy(r => r.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (model is null) return null;

        var result = _rehydrator.Rehydrate(model);
        if (result.IsError)
        {
            _logger.LogWarning("Failed to rehydrate ImportScriptRun {RunId}: {Error}",
                model.Id, result.FirstError.Description);
            return null;
        }

        TrackExisting(result.Value.Id, result.Value, model);
        return result.Value;
    }

    public Task<bool> HasRunningRunAsync(string scriptId, CancellationToken cancellationToken = default) =>
        _dbContext.ImportScriptRuns.AnyAsync(
            r => r.ScriptId == scriptId && r.Status == ImportScriptRunStatus.Running.ToString(),
            cancellationToken);

    public async Task<IReadOnlyList<ImportScriptRun>> GetAllRunningAsync(CancellationToken cancellationToken = default)
    {
        var models = await _dbContext.ImportScriptRuns
            .Where(r => r.Status == ImportScriptRunStatus.Running.ToString())
            .ToListAsync(cancellationToken);

        var runs = new List<ImportScriptRun>(models.Count);
        foreach (var model in models)
        {
            var result = _rehydrator.Rehydrate(model);
            if (result.IsError)
            {
                _logger.LogWarning("Failed to rehydrate ImportScriptRun {RunId} during orphan recovery: {Error}",
                    model.Id, result.FirstError.Description);
                continue;
            }
            TrackExisting(result.Value.Id, result.Value, model);
            runs.Add(result.Value);
        }
        return runs;
    }

    public async Task<IReadOnlyList<ImportScriptRun>> GetByScriptIdAsync(
        string scriptId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var models = await _dbContext.ImportScriptRuns
            .Where(r => r.ScriptId == scriptId)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return RehydrateAll(models);
    }

    public async Task<IReadOnlyList<ImportScriptRun>> GetPagedAsync(
        string? scriptId, string? status, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ImportScriptRuns.AsQueryable();
        if (scriptId is not null) query = query.Where(r => r.ScriptId == scriptId);
        if (status is not null)   query = query.Where(r => r.Status == status);

        var models = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return RehydrateAll(models);
    }

    public async Task<int> CountAsync(
        string? scriptId, string? status, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ImportScriptRuns.AsQueryable();
        if (scriptId is not null) query = query.Where(r => r.ScriptId == scriptId);
        if (status is not null)   query = query.Where(r => r.Status == status);
        return await query.CountAsync(cancellationToken);
    }

    private List<ImportScriptRun> RehydrateAll(List<ImportScriptRunPersistenceModel> models)
    {
        var runs = new List<ImportScriptRun>(models.Count);
        foreach (var model in models)
        {
            var result = _rehydrator.Rehydrate(model);
            if (result.IsError)
            {
                _logger.LogWarning("Failed to rehydrate ImportScriptRun {RunId}: {Error}",
                    model.Id, result.FirstError.Description);
                continue;
            }
            runs.Add(result.Value);
        }
        return runs;
    }
}
