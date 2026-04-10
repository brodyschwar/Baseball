using ErrorOr;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Abstractions.ExternalServices;

/// <summary>
/// Abstraction over gRPC calls to StadiumService. Concrete implementation lives in
/// Infrastructure and uses the generated gRPC client from Baseball.Contracts.
/// </summary>
public interface IStadiumServiceClient
{
    /// <summary>
    /// Returns true if the stadium was active (open, not yet closed) on the given date.
    /// Error.NotFound if the stadium does not exist.
    /// </summary>
    Task<ErrorOr<bool>> WasStadiumActiveOnAsync(
        StadiumId stadiumId, DateOnly date, CancellationToken ct = default);
}
