using ErrorOr;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Domain;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Abstractions.Mapping;
using PlayerService.Infrastructure.Abstractions.Outbox;

namespace PlayerService.Infrastructure.Repositories;

/// <summary>
/// Base repository that keeps domain aggregates in in-memory dictionaries until
/// <see cref="Synchronize"/> is called by the unit of work, at which point it maps
/// them to persistence models and registers them with the EF Core change tracker.
/// <c>SaveChangesAsync</c> remains the responsibility of the unit of work.
/// </summary>
public abstract class SynchronizedRepository<TAggregateRoot, TId, TPersistenceModel>(
    IMapper<TAggregateRoot, TPersistenceModel> _mapper,
    IRehydrator<TPersistenceModel, TAggregateRoot> _rehydrator,
    Func<TId, TPersistenceModel> _createPersistenceModelInstance,
    IOutboxWriter _outboxWriter)
    : IRepository<TAggregateRoot, TId>, IPersistenceSynchronizer
    where TAggregateRoot : AggregateRoot<TId>
    where TId : notnull
    where TPersistenceModel : class
{
    // Aggregates pending INSERT — not yet mapped to a persistence model.
    private readonly Dictionary<TId, TAggregateRoot> _pending = new();

    // Aggregates loaded from the database, paired with the persistence model they
    // were rehydrated from. Synchronize() maps state back into the same instance
    // so EF Core's change tracker sees the diff.
    private readonly Dictionary<TId, (TAggregateRoot Aggregate, TPersistenceModel Model)> _cache = new();

    // Aggregates pending DELETE — kept so the PK is available for the stub on sync.
    private readonly Dictionary<TId, TAggregateRoot> _removables = new();

    // ── Abstract persistence operations ───────────────────────────────────────
    protected abstract Task<ErrorOr<TPersistenceModel>> GetPersistenceModelAsync(
        TId id, CancellationToken cancellationToken);
    protected abstract ErrorOr<Success> AddPersistenceModel(TPersistenceModel persistenceModel);
    protected abstract ErrorOr<Success> UpdatePersistenceModel(TPersistenceModel persistenceModel);
    protected abstract ErrorOr<Success> DeletePersistenceModel(TPersistenceModel stub);

    // ── IRepository ───────────────────────────────────────────────────────────
    public async Task<ErrorOr<TAggregateRoot>> GetByIdAsync(
        TId id, CancellationToken cancellationToken = default)
    {
        if (TryGetFromCache(id, out var cached)) return cached;

        var modelResult = await GetPersistenceModelAsync(id, cancellationToken);
        if (modelResult.IsError) return modelResult.Errors;

        var rehydrateResult = _rehydrator.Rehydrate(modelResult.Value);
        if (rehydrateResult.IsError) return rehydrateResult.Errors;

        var aggregate = rehydrateResult.Value;
        // Drain any events emitted as a side-effect of rehydration (should be zero).
        aggregate.PullDomainEvents();

        _cache[id] = (aggregate, modelResult.Value);
        return aggregate;
    }

    public Task<ErrorOr<Success>> AddAsync(
        TAggregateRoot aggregateRoot, CancellationToken cancellationToken = default)
    {
        _pending[aggregateRoot.Id] = aggregateRoot;
        return Task.FromResult<ErrorOr<Success>>(Result.Success);
    }

    public ErrorOr<Success> Remove(TAggregateRoot aggregateRoot)
    {
        // An aggregate added and removed within the same unit of work never reaches the DB.
        if (!_pending.Remove(aggregateRoot.Id))
        {
            _cache.Remove(aggregateRoot.Id);
            _removables[aggregateRoot.Id] = aggregateRoot;
        }

        return Result.Success;
    }

    // ── IPersistenceSynchronizer ──────────────────────────────────────────────
    public ErrorOr<Success> Synchronize()
    {
        foreach (var (id, aggregate) in _pending)
        {
            var model = _createPersistenceModelInstance(id);
            var mapResult = _mapper.Map(aggregate, model);
            if (mapResult.IsError) return mapResult.Errors;

            var addResult = AddPersistenceModel(model);
            if (addResult.IsError) return addResult.Errors;

            var writeResult = WriteOutboxMessages(aggregate);
            if (writeResult.IsError) return writeResult.Errors;
        }

        foreach (var (_, (aggregate, model)) in _cache)
        {
            var mapResult = _mapper.Map(aggregate, model);
            if (mapResult.IsError) return mapResult.Errors;

            var updateResult = UpdatePersistenceModel(model);
            if (updateResult.IsError) return updateResult.Errors;

            var writeResult = WriteOutboxMessages(aggregate);
            if (writeResult.IsError) return writeResult.Errors;
        }

        foreach (var (id, aggregate) in _removables)
        {
            var stub = _createPersistenceModelInstance(id);
            var deleteResult = DeletePersistenceModel(stub);
            if (deleteResult.IsError) return deleteResult.Errors;

            var writeResult = WriteOutboxMessages(aggregate);
            if (writeResult.IsError) return writeResult.Errors;
        }

        _pending.Clear();
        _cache.Clear();
        _removables.Clear();

        return Result.Success;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private ErrorOr<Success> WriteOutboxMessages(TAggregateRoot aggregate)
    {
        // PullDomainEvents drains the aggregate's queue so re-running Synchronize
        // (or saving the same aggregate twice) does not double-publish.
        foreach (var @event in aggregate.PullDomainEvents())
        {
            var result = _outboxWriter.Write(@event);
            if (result.IsError) return result.Errors;
        }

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
