using System.Text.Json;
using ImportService.Application.Abstractions.Importing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;

namespace ImportService.Infrastructure.Importing;

public class EntityImporterDispatcher(IEnumerable<IEntityImporter> importers) : IEntityImporterDispatcher
{
    private readonly IReadOnlyDictionary<EntityType, IEntityImporter> _importers =
        importers.ToDictionary(i => i.EntityType);

    public async Task<ImportResult> DispatchValidateAsync(ImportRow row, CancellationToken ct)
    {
        if (!_importers.TryGetValue(row.EntityType, out var importer))
            return ImportResult.Failure($"No importer registered for entity type '{row.EntityType}'.");

        var dto = Deserialize(row);
        return dto is null
            ? ImportResult.Failure($"Failed to deserialize payload for entity type '{row.EntityType}'.")
            : await importer.ValidateAsync(dto, ct);
    }

    public async Task<ImportResult> DispatchImportAsync(ImportRow row, CancellationToken ct)
    {
        if (!_importers.TryGetValue(row.EntityType, out var importer))
            return ImportResult.Failure($"No importer registered for entity type '{row.EntityType}'.");

        var dto = Deserialize(row);
        return dto is null
            ? ImportResult.Failure($"Failed to deserialize payload for entity type '{row.EntityType}'.")
            : await importer.ImportAsync(dto, ct);
    }

    private static object? Deserialize(ImportRow row) => row.EntityType switch
    {
        EntityType.League     => JsonSerializer.Deserialize<LeagueRowDto>(row.RawPayload),
        EntityType.Conference => JsonSerializer.Deserialize<ConferenceRowDto>(row.RawPayload),
        EntityType.Division   => JsonSerializer.Deserialize<DivisionRowDto>(row.RawPayload),
        EntityType.Stadium    => JsonSerializer.Deserialize<StadiumRowDto>(row.RawPayload),
        _ => null
    };
}
