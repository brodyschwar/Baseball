using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ImportService.Infrastructure.ExternalApis.MlbStatsApi;

/// <summary>
/// Typed HTTP client for the MLB Stats API.
/// Base address is configured via <c>ExternalApis:MlbStatsApi:BaseUrl</c> in appsettings.
/// </summary>
public sealed class MlbStatsApiClient
{
    private readonly HttpClient _http;

    public MlbStatsApiClient(HttpClient http) => _http = http;

    /// <summary>
    /// Returns all players on the 40-man roster for <paramref name="season"/>.
    /// The MLB Stats API returns the full biographical record in the bulk response —
    /// no per-player follow-up call is required.
    /// </summary>
    public async Task<IReadOnlyList<MlbStatsApiPlayerDto>> GetPlayersForSeasonAsync(
        int season, CancellationToken ct)
    {
        var response = await _http.GetFromJsonAsync<SeasonPlayersResponse>(
            $"/api/v1/sports/1/players?season={season}", ct);
        return response?.People ?? [];
    }

    private sealed record SeasonPlayersResponse(
        [property: JsonPropertyName("people")] List<MlbStatsApiPlayerDto>? People);
}
