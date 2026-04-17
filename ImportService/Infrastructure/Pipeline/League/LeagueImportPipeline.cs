using ImportService.Application.Abstractions.Pipeline;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ImportService.Infrastructure.Pipeline.League;

/// <summary>
/// ETL pipeline for <see cref="EntityType.League"/> rows.
/// TODO: inject LeagueService gRPC client when LeagueService is built.
/// </summary>
public sealed class LeagueImportPipeline(ILogger<LeagueImportPipeline> logger) : IImportPipeline<LeagueRowDto>
{
    public EntityType EntityType => EntityType.League;

    public Task<ResolvedAction> ResolveAsync(LeagueRowDto row, ConflictMode mode, CancellationToken ct)
    {
        if (mode == ConflictMode.UpdateExisting)
        {
            logger.LogWarning(
                "ConflictMode.UpdateExisting requested for {EntityType} but no update RPC exists; " +
                "falling back to SkipExisting.", EntityType.League);
            mode = ConflictMode.SkipExisting;
        }

        // TODO: for SkipExisting / FailOnConflict:
        //   call LeagueService.GetLeagueByExternalId(source, row.ExternalId)
        //   and return SkipAction / FailAction accordingly.
        // For now, always create.
        ResolvedAction action = new CreateAction(
            EntityType.League,
            new RegisterLeagueCommand(row.ExternalId, row.Name, row.Abbreviation));
        return Task.FromResult(action);
    }

    public Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct)
    {
        // TODO: call LeagueService.RegisterLeague / UpdateLeague gRPC endpoint.
        throw new NotImplementedException("LeagueService gRPC client is not yet configured.");
    }
}

internal record RegisterLeagueCommand(string ExternalId, string Name, string Abbreviation);
