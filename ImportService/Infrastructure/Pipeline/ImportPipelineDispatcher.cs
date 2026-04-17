using ImportService.Application.Abstractions.Pipeline;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;

namespace ImportService.Infrastructure.Pipeline;

/// <summary>
/// Runtime dispatcher that routes an <see cref="ImportRow"/> to the correct
/// <see cref="IImportPipeline{TDto}"/> by <see cref="EntityType"/>.
/// </summary>
public sealed class ImportPipelineDispatcher : IImportPipelineDispatcher
{
    private readonly IReadOnlyDictionary<EntityType, IPipelineDispatchEntry> _registry;

    internal ImportPipelineDispatcher(IEnumerable<IPipelineDispatchEntry> entries)
    {
        _registry = entries.ToDictionary(e => e.EntityType);
    }

    public bool IsRegistered(EntityType entityType) => _registry.ContainsKey(entityType);

    public Task<ResolvedAction> ResolveAsync(ImportRow row, ConflictMode mode, CancellationToken ct)
    {
        var entry = GetEntry(row.EntityType);
        return entry.ResolveAsync(row, mode, ct);
    }

    public Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct)
    {
        var entry = GetEntry(action.EntityType);
        return entry.LoadAsync(action, ct);
    }

    private IPipelineDispatchEntry GetEntry(EntityType entityType)
    {
        if (!_registry.TryGetValue(entityType, out var entry))
            throw new InvalidOperationException(
                $"No pipeline registered for EntityType '{entityType}'. " +
                $"Registered types: {string.Join(", ", _registry.Keys)}.");
        return entry;
    }
}
