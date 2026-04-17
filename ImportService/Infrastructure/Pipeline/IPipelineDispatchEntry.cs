using ImportService.Application.Abstractions.Pipeline;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;

namespace ImportService.Infrastructure.Pipeline;

/// <summary>
/// Non-generic entry in the pipeline dispatcher's registry.
/// Wraps a typed <see cref="IImportPipeline{TDto}"/> so the dispatcher can operate
/// on raw <see cref="ImportRow"/> aggregates without knowing the DTO type at compile time.
/// </summary>
internal interface IPipelineDispatchEntry
{
    EntityType EntityType { get; }
    Task<ResolvedAction> ResolveAsync(ImportRow row, ConflictMode mode, CancellationToken ct);
    Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct);
}
