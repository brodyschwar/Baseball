using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Domain;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Abstractions.Mapping;

namespace ImportService.Infrastructure.Repositories;

/// <summary>
/// Base repository that keeps domain aggregates in in-memory dictionaries until
/// <see cref="Synchronize"/> is called by the unit of work, at which point it maps
/// them to persistence models and registers them with the EF Core change tracker.
/// <c>SaveChangesAsync</c> remains the responsibility of the unit of work.
///
/// ImportService deviation: no outbox. Domain events are cleared after sync but
/// not written to any persistence store.
/// </summary>
public abstract class SynchronizedRepository<TAggregateRoot, TId, TPersistenceModel>(
    IMapper<TAggregateRoot, TPersistenceModel> _mapper,
    IRehydrator<TPersistenceModel, TAggregateRoot> _rehydrator,
    Func<TId, TPersistenceModel> _createPersistenceModelInstance)
    : IRepository<TAggregateRoot, TId>, IPersistenceSynchronizer
    where TAggregateRoot : AggregateRoot<TId>
    where TId : notnull
    where TPersistenceModel : class
{
    private readonly Dictionary<TId, TAggregateRoot> _pending = new();
    private readonly Dictionary<TId, (TAggregateRoot Aggregate, TPersistenceModel Model)> _cache = new();
    private readonly Dictionary<TId, TAggregateRoot> _removables = new();

    protected abstract Task<ErrorOr<TPersistenceModel>> GetPersistenceModelAsync(
        TId id, CancellationToken cancellationToken);
    protected abstract ErrorOr<Success> AddPersistenceModel(TPersistenceModel persistenceModel);
    protected abstract ErrorOr<Success> UpdatePersistenceModel(TPersistenceModel persistenceModel);
    protected abstract ErrorOr<Success> DeletePersistenceModel(TPersistenceModel stub);

    public async Task<ErrorOr<TAggregateRoot>> GetByIdAsync(
        TId id, CancellationToken cancellationToken = default)
    {
        if (TryGetFromCache(id, out var cached)) return cached;

        var modelResult = await GetPersistenceModelAsync(id, cancellationToken);
        if (modelResult.IsError) return modelResult.Errors;

        var rehydrateResult = _rehydrator.Rehydrate(modelResult.Value);
        if (rehydrateResult.IsError) return rehydrateResult.Errors;

        var aggregate = rehydrateResult.Value;
        _cache[id] = (aggregate, modelResult.Value);
        return aggregate;
    }

    public Task<ErrorOr<Success>> AddAsync(
        TAggregateRoot aggregateRoot, CancellationToken cancellationToken = default)
    {
        _pending[aggregateRoot.Id] = aggregateRoot;
        return Task.FromResult<ErrorOr<Success>>(Result.Success);
    }

    public ErrorOr<Success> Update(TAggregateRoot aggregateRoot)
    {
        // Aggregates already in _cache or _pending are synchronized automatically.
        // This is a no-op for those; it exists for symmetry with IRepository contract.
        return Result.Success;
    }

    public ErrorOr<Success> Remove(TAggregateRoot aggregateRoot)
    {
        if (!_pending.Remove(aggregateRoot.Id))
        {
            _cache.Remove(aggregateRoot.Id);
            _removables[aggregateRoot.Id] = aggregateRoot;
        }
        return Result.Success;
    }

    /// <summary>
    /// Adds a bulk-loaded aggregate+model pair to the tracking cache so that
    /// subsequent mutations are picked up by <see cref="Synchronize"/>.
    /// </summary>
    protected void TrackExisting(TId id, TAggregateRoot aggregate, TPersistenceModel model)
    {
        _cache[id] = (aggregate, model);
    }

    public ErrorOr<Success> Synchronize()
    {
        // Step 1: Re-map mutations on aggregates that were loaded from the DB this scope.
        // _cache is NOT cleared after each commit so that multiple CommitAsync calls within
        // the same DI scope (e.g. MarkStarted → BeginStep → CompleteStep) all persist correctly.
        foreach (var (_, (aggregate, model)) in _cache)
        {
            var mapResult = _mapper.Map(aggregate, model);
            if (mapResult.IsError) return mapResult.Errors;

            var updateResult = UpdatePersistenceModel(model);
            if (updateResult.IsError) return updateResult.Errors;

            aggregate.ClearDomainEvents();
        }

        // Step 2: Insert newly-added aggregates and promote them into _cache so that any
        // mutations made after the first CommitAsync are picked up by subsequent syncs.
        foreach (var (id, aggregate) in _pending)
        {
            var model = _createPersistenceModelInstance(id);
            var mapResult = _mapper.Map(aggregate, model);
            if (mapResult.IsError) return mapResult.Errors;

            var addResult = AddPersistenceModel(model);
            if (addResult.IsError) return addResult.Errors;

            aggregate.ClearDomainEvents();
            _cache[id] = (aggregate, model);
        }
        _pending.Clear();

        // Step 3: Delete removals and evict from cache.
        foreach (var (id, aggregate) in _removables)
        {
            _cache.Remove(id);
            var stub = _createPersistenceModelInstance(id);
            var deleteResult = DeletePersistenceModel(stub);
            if (deleteResult.IsError) return deleteResult.Errors;

            aggregate.ClearDomainEvents();
        }
        _removables.Clear();

        return Result.Success;
    }

    private bool TryGetFromCache(TId id, out TAggregateRoot cached)
    {
        if (_pending.TryGetValue(id, out cached!)) return true;
        if (_cache.TryGetValue(id, out var entry))
        {
            cached = entry.Aggregate;
            return true;
        }
        cached = null!;
        return false;
    }
}
