using ErrorOr;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Abstractions.ExternalServices;

/// <summary>
/// Abstraction over gRPC calls to LeagueService. Concrete implementation lives in
/// Infrastructure and uses the generated gRPC client from Baseball.Contracts.
/// </summary>
public interface ILeagueServiceClient
{
    /// <summary>Returns Success if the league exists, or Error.NotFound if not.</summary>
    Task<ErrorOr<Success>> LeagueExistsAsync(LeagueId leagueId, CancellationToken ct = default);

    /// <summary>
    /// Returns the division's conference and owning league for validation and
    /// <c>ConferenceId</c> derivation. Error.NotFound if the division does not exist.
    /// </summary>
    Task<ErrorOr<DivisionDetail>> GetDivisionAsync(DivisionId divisionId, CancellationToken ct = default);
}
