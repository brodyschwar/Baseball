using ErrorOr;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Abstractions.ExternalServices;

/// <summary>
/// Abstraction over gRPC calls to TeamService. Concrete implementation lives in
/// Infrastructure and uses the generated gRPC client from Baseball.Contracts.
/// </summary>
public interface ITeamServiceClient
{
    /// <summary>Returns Success if the team exists, or Error.NotFound if not.</summary>
    Task<ErrorOr<Success>> TeamExistsAsync(TeamId teamId, CancellationToken ct = default);
}
