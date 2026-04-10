using ErrorOr;
using Grpc.Core;

namespace SeasonService.Infrastructure.Extensions;

/// <summary>
/// Converts a <see cref="RpcException"/> to an <see cref="Error"/> using a canonical
/// status-code mapping.
///
/// Handlers that need custom semantics for a specific status code — for example,
/// treating <see cref="StatusCode.NotFound"/> as a boolean <c>false</c> rather than
/// an error — should catch that code explicitly before falling through to this extension.
/// </summary>
public static class RpcExceptionExtensions
{
    /// <summary>
    /// Maps the exception's <see cref="RpcException.StatusCode"/> to the closest
    /// <see cref="Error"/> type.  <paramref name="servicePrefix"/> is used as the
    /// error-code prefix so callers can produce service-specific codes
    /// (e.g. <c>"LeagueService"</c> → <c>"LeagueService.NotFound"</c>).
    /// </summary>
    public static Error ToError(this RpcException ex, string servicePrefix = "ExternalService") =>
        ex.StatusCode switch
        {
            StatusCode.NotFound =>
                Error.NotFound($"{servicePrefix}.NotFound", ex.Status.Detail),

            StatusCode.AlreadyExists =>
                Error.Conflict($"{servicePrefix}.AlreadyExists", ex.Status.Detail),

            StatusCode.InvalidArgument =>
                Error.Validation($"{servicePrefix}.InvalidArgument", ex.Status.Detail),

            StatusCode.PermissionDenied =>
                Error.Forbidden($"{servicePrefix}.PermissionDenied", ex.Status.Detail),

            StatusCode.Unauthenticated =>
                Error.Unauthorized($"{servicePrefix}.Unauthenticated", ex.Status.Detail),

            StatusCode.Unavailable or StatusCode.DeadlineExceeded =>
                Error.Failure($"{servicePrefix}.Unavailable", ex.Status.Detail),

            _ =>
                Error.Failure(
                    $"{servicePrefix}.Unexpected",
                    $"Unexpected gRPC status {ex.StatusCode}: {ex.Status.Detail}")
        };
}
