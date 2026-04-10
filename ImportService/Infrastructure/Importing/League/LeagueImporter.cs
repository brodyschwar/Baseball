using ImportService.Application.Abstractions.Importing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Importing.League;

/// <summary>
/// Imports leagues via the LeagueService gRPC API.
/// </summary>
/// <remarks>
/// TODO: inject and call LeagueService gRPC client when <c>Baseball.Contracts.League</c>
/// NuGet package is published. Steps:
/// <list type="number">
/// <item>Call <c>GetLeagueByExternalId(Retrosheet, row.ExternalId)</c> — if found, return
/// <see cref="ImportResult.Success"/> (idempotency skip).</item>
/// <item>Call <c>RegisterLeague(name, abbreviation)</c> to create the league.</item>
/// <item>Call <c>AssignLeagueExternalId(leagueId, Retrosheet, row.ExternalId)</c>.</item>
/// </list>
/// </remarks>
public class LeagueImporter : IEntityImporter<LeagueRowDto>
{
    public EntityType EntityType => EntityType.League;

    public Task<ImportResult> ValidateAsync(object rowDto, CancellationToken ct)
        => ValidateAsync((LeagueRowDto)rowDto, ct);

    public Task<ImportResult> ImportAsync(object rowDto, CancellationToken ct)
        => ImportAsync((LeagueRowDto)rowDto, ct);

    public Task<ImportResult> ValidateAsync(LeagueRowDto row, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(row.Name))
            return Task.FromResult(ImportResult.Failure("Name is required."));
        if (string.IsNullOrWhiteSpace(row.Abbreviation))
            return Task.FromResult(ImportResult.Failure("Abbreviation is required."));
        return Task.FromResult(ImportResult.Success());
    }

    public Task<ImportResult> ImportAsync(LeagueRowDto row, CancellationToken ct) =>
        Task.FromResult(ImportResult.Failure(
            "LeagueService gRPC client not yet available. " +
            "Publish the Baseball.Contracts.League package and wire the client before enabling league imports."));
}
