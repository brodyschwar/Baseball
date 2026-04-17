using ImportService.Application.Abstractions.Pipeline;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ImportService.Infrastructure.Pipeline.League;

/// <summary>
/// ETL pipeline for <see cref="EntityType.Conference"/> rows.
/// TODO: inject LeagueService gRPC client when LeagueService is built.
/// </summary>
public sealed class ConferenceImportPipeline(ILogger<ConferenceImportPipeline> logger) : IImportPipeline<ConferenceRowDto>
{
    public EntityType EntityType => EntityType.Conference;

    public Task<ResolvedAction> ResolveAsync(ConferenceRowDto row, ConflictMode mode, CancellationToken ct)
    {
        if (mode == ConflictMode.UpdateExisting)
        {
            logger.LogWarning(
                "ConflictMode.UpdateExisting requested for {EntityType} but no update RPC exists; " +
                "falling back to SkipExisting.", EntityType.Conference);
            mode = ConflictMode.SkipExisting;
        }

        // TODO: call LeagueService.GetConferenceByExternalId for non-Blind modes.
        ResolvedAction action = new CreateAction(
            EntityType.Conference,
            new RegisterConferenceCommand(row.ExternalId, row.Name, row.LeagueExternalId, row.EffectiveFrom));
        return Task.FromResult(action);
    }

    public Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct)
    {
        // TODO: call LeagueService.RegisterConference gRPC endpoint.
        throw new NotImplementedException("LeagueService gRPC client is not yet configured.");
    }
}

internal record RegisterConferenceCommand(
    string ExternalId,
    string Name,
    string LeagueExternalId,
    DateOnly EffectiveFrom);
