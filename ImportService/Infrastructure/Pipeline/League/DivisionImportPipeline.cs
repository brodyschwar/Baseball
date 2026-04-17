using ImportService.Application.Abstractions.Pipeline;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ImportService.Infrastructure.Pipeline.League;

/// <summary>
/// ETL pipeline for <see cref="EntityType.Division"/> rows.
/// TODO: inject LeagueService gRPC client when LeagueService is built.
/// </summary>
public sealed class DivisionImportPipeline(ILogger<DivisionImportPipeline> logger) : IImportPipeline<DivisionRowDto>
{
    public EntityType EntityType => EntityType.Division;

    public Task<ResolvedAction> ResolveAsync(DivisionRowDto row, ConflictMode mode, CancellationToken ct)
    {
        if (mode == ConflictMode.UpdateExisting)
        {
            logger.LogWarning(
                "ConflictMode.UpdateExisting requested for {EntityType} but no update RPC exists; " +
                "falling back to SkipExisting.", EntityType.Division);
            mode = ConflictMode.SkipExisting;
        }

        // TODO: call LeagueService.GetDivisionByExternalId for non-Blind modes.
        ResolvedAction action = new CreateAction(
            EntityType.Division,
            new RegisterDivisionCommand(row.ExternalId, row.Name, row.ConferenceExternalId, row.EffectiveFrom));
        return Task.FromResult(action);
    }

    public Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct)
    {
        // TODO: call LeagueService.RegisterDivision gRPC endpoint.
        throw new NotImplementedException("LeagueService gRPC client is not yet configured.");
    }
}

internal record RegisterDivisionCommand(
    string ExternalId,
    string Name,
    string ConferenceExternalId,
    DateOnly EffectiveFrom);
