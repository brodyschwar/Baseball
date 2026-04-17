using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;

namespace ImportService.Application.Abstractions.Pipeline;

/// <summary>
/// Bridges the polling worker (which operates on raw <see cref="ImportRow"/> aggregates
/// with no compile-time DTO type) and the typed <see cref="IImportPipeline{TDto}"/> implementations.
/// Reads <c>row.EntityType</c>, deserializes <c>row.RawPayload</c> to the matching DTO,
/// and delegates to the registered pipeline.
/// </summary>
public interface IImportPipelineDispatcher
{
    /// <summary>
    /// Returns <c>true</c> if a pipeline is registered for the given <paramref name="entityType"/>.
    /// Use this at upload time to fail fast before staging rows.
    /// </summary>
    bool IsRegistered(EntityType entityType);

    /// <summary>
    /// Deserializes <c>row.RawPayload</c> to the correct <c>TDto</c>, then delegates to
    /// the registered <see cref="IImportPipeline{TDto}.ResolveAsync"/>.
    /// </summary>
    Task<ResolvedAction> ResolveAsync(ImportRow row, ConflictMode mode, CancellationToken ct);

    /// <summary>
    /// Delegates to the registered <see cref="IImportPipeline{TDto}.LoadAsync"/>.
    /// The <paramref name="action"/> must have been produced by <see cref="ResolveAsync"/>.
    /// </summary>
    Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct);
}
