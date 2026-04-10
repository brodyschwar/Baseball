using ImportService.Domain.ImportRow;

namespace ImportService.Application.Abstractions.Importing;

/// <summary>
/// Bridges the polling worker (which operates on raw <see cref="ImportRow"/> aggregates)
/// and the typed <see cref="IEntityImporter{TRowDto}"/> implementations.
/// Reads <c>row.EntityType</c>, deserializes <c>row.RawPayload</c> to the matching DTO,
/// and delegates to the registered importer.
/// </summary>
public interface IEntityImporterDispatcher
{
    Task<ImportResult> DispatchValidateAsync(ImportRow row, CancellationToken ct);
    Task<ImportResult> DispatchImportAsync(ImportRow row, CancellationToken ct);
}
