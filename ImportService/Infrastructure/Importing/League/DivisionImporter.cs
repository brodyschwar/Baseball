using ImportService.Application.Abstractions.Importing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Importing.League;

/// <summary>
/// Imports divisions via the LeagueService gRPC API.
/// </summary>
/// <remarks>
/// TODO: inject and call LeagueService gRPC client when <c>Baseball.Contracts.League</c>
/// NuGet package is published. Steps:
/// <list type="number">
/// <item>Call <c>GetConferenceByExternalId(Retrosheet, row.ConferenceExternalId)</c> to resolve the parent conference.
/// Return <see cref="ImportResult.Failure"/> if the conference does not exist.</item>
/// <item>Call <c>AddDivision(conferenceId, name, effectiveFrom)</c>.</item>
/// <item>Idempotency: if <c>GetDivisionByExternalId</c> RPC exists, skip if already present.</item>
/// </list>
/// </remarks>
public class DivisionImporter : IEntityImporter<DivisionRowDto>
{
    public EntityType EntityType => EntityType.Division;

    public Task<ImportResult> ValidateAsync(object rowDto, CancellationToken ct)
        => ValidateAsync((DivisionRowDto)rowDto, ct);

    public Task<ImportResult> ImportAsync(object rowDto, CancellationToken ct)
        => ImportAsync((DivisionRowDto)rowDto, ct);

    public Task<ImportResult> ValidateAsync(DivisionRowDto row, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(row.Name))
            return Task.FromResult(ImportResult.Failure("Name is required."));
        if (string.IsNullOrWhiteSpace(row.ConferenceExternalId))
            return Task.FromResult(ImportResult.Failure("ConferenceExternalId is required."));
        return Task.FromResult(ImportResult.Success());
    }

    public Task<ImportResult> ImportAsync(DivisionRowDto row, CancellationToken ct) =>
        Task.FromResult(ImportResult.Failure(
            "LeagueService gRPC client not yet available. " +
            "Publish the Baseball.Contracts.League package and wire the client before enabling division imports."));
}
