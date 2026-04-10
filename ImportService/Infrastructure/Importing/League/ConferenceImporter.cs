using ImportService.Application.Abstractions.Importing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Importing.League;

/// <summary>
/// Imports conferences via the LeagueService gRPC API.
/// </summary>
/// <remarks>
/// TODO: inject and call LeagueService gRPC client when <c>Baseball.Contracts.League</c>
/// NuGet package is published. Steps:
/// <list type="number">
/// <item>Call <c>GetLeagueByExternalId(Retrosheet, row.LeagueExternalId)</c> to resolve the parent league.
/// Return <see cref="ImportResult.Failure"/> if the league does not exist.</item>
/// <item>Call <c>AddConference(leagueId, name, effectiveFrom)</c>.</item>
/// <item>Idempotency: if <c>GetConferenceByExternalId</c> RPC exists, skip if already present.</item>
/// </list>
/// </remarks>
public class ConferenceImporter : IEntityImporter<ConferenceRowDto>
{
    public EntityType EntityType => EntityType.Conference;

    public Task<ImportResult> ValidateAsync(object rowDto, CancellationToken ct)
        => ValidateAsync((ConferenceRowDto)rowDto, ct);

    public Task<ImportResult> ImportAsync(object rowDto, CancellationToken ct)
        => ImportAsync((ConferenceRowDto)rowDto, ct);

    public Task<ImportResult> ValidateAsync(ConferenceRowDto row, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(row.Name))
            return Task.FromResult(ImportResult.Failure("Name is required."));
        if (string.IsNullOrWhiteSpace(row.LeagueExternalId))
            return Task.FromResult(ImportResult.Failure("LeagueExternalId is required."));
        return Task.FromResult(ImportResult.Success());
    }

    public Task<ImportResult> ImportAsync(ConferenceRowDto row, CancellationToken ct) =>
        Task.FromResult(ImportResult.Failure(
            "LeagueService gRPC client not yet available. " +
            "Publish the Baseball.Contracts.League package and wire the client before enabling conference imports."));
}
