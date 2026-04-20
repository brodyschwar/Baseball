using Baseball.Contracts.Player.V1;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.Enums;
using ImportService.Infrastructure.ExternalApis.MlbStatsApi;

namespace ImportService.Infrastructure.Scripts.Definitions.MlbStatsApiPlayers;

/// <summary>
/// Imports MLB player biographical data from the MLB Stats API.
/// Fetches all players across a configurable season range, deduplicates by MLB player ID,
/// and issues one <c>RegisterPlayer</c> RPC per unique player.
/// </summary>
public sealed class MlbStatsApiPlayersScript : IImportScript<MlbStatsApiPlayersParams>
{
    public string Id          => "mlb-stats-api-players";
    public string Name        => "MLB Stats API — Players";
    public string Description =>
        "Fetches all MLB players across a season range from statsapi.mlb.com, " +
        "deduplicates by MLB player ID, and registers each unique player in PlayerService. " +
        "Known v1 limitation: all players are registered with Active status regardless of " +
        "the 'active' flag returned by the API.";

    public IReadOnlyList<EntityType>   EntityTypes      => [EntityType.Player];
    public IReadOnlyList<ImportSource> SupportedSources => [ImportSource.MlbStatsApi];

    public IReadOnlyList<ParameterDescriptor> Parameters =>
    [
        new ParameterDescriptor(
            "seasonFrom",
            ParameterType.Integer,
            Required:     true,
            Description:  "First MLB season year to fetch (e.g. 2000).",
            DefaultValue: null),

        new ParameterDescriptor(
            "seasonTo",
            ParameterType.Integer,
            Required:     true,
            Description:  "Last MLB season year to fetch, inclusive (e.g. 2025).",
            DefaultValue: null),
    ];

    public MlbStatsApiPlayersParams ParseParameters(IReadOnlyDictionary<string, string> raw)
    {
        var seasonFrom = raw.TryGetValue("seasonFrom", out var sf) && int.TryParse(sf, out var f) ? f : 0;
        var seasonTo   = raw.TryGetValue("seasonTo",   out var st) && int.TryParse(st, out var t) ? t : 0;
        return new MlbStatsApiPlayersParams(seasonFrom, seasonTo);
    }

    public IReadOnlyList<IScriptStep<MlbStatsApiPlayersParams>> BuildTypedSteps(
        IServiceProvider scope) =>
    [
        new RegisterPlayersStep(
            scope.GetRequiredService<MlbStatsApiClient>(),
            scope.GetRequiredService<PlayerCommandService.PlayerCommandServiceClient>(),
            scope.GetRequiredService<PlayerQueryService.PlayerQueryServiceClient>()),
    ];
}
