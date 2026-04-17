using ImportService.Domain.Enums;

namespace ImportService.Application.Abstractions.Pipeline;

/// <summary>
/// Typed ETL pipeline for a single entity type. Implementations live in Infrastructure.
/// </summary>
public interface IImportPipeline<in TDto>
{
    EntityType EntityType { get; }

    /// <summary>
    /// Conflict-check and command construction. No writes.
    /// Called for every item before any <see cref="LoadAsync"/> call (AllOrNothing),
    /// or immediately before each <see cref="LoadAsync"/> in normal mode.
    /// </summary>
    Task<ResolvedAction> ResolveAsync(TDto row, ConflictMode mode, CancellationToken ct);

    /// <summary>
    /// Execute the action produced by <see cref="ResolveAsync"/>. Writes only.
    /// Does not re-examine existence.
    /// </summary>
    Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct);
}
