using System.Text.Json;
using ImportService.Application.Abstractions.Pipeline;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;

namespace ImportService.Infrastructure.Pipeline;

/// <summary>
/// Typed wrapper that deserializes <see cref="ImportRow.RawPayload"/> to
/// <typeparamref name="TDto"/> and delegates to the registered pipeline.
/// </summary>
internal sealed class PipelineDispatchEntry<TDto>(IImportPipeline<TDto> pipeline) : IPipelineDispatchEntry
{
    public EntityType EntityType => pipeline.EntityType;

    public Task<ResolvedAction> ResolveAsync(ImportRow row, ConflictMode mode, CancellationToken ct)
    {
        var dto = JsonSerializer.Deserialize<TDto>(row.RawPayload)
            ?? throw new InvalidOperationException(
                $"Failed to deserialize RawPayload for row {row.Id.Value} to {typeof(TDto).Name}.");
        return pipeline.ResolveAsync(dto, mode, ct);
    }

    public Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct) =>
        pipeline.LoadAsync(action, ct);
}
