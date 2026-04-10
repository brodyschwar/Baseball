using ErrorOr;
using Grpc.Core;

namespace SeasonService.Presentation.Extensions;

public static class ErrorOrToRpcException
{
    public static RpcException ToRpcException(this List<Error> errors)
    {
        if (errors.Count == 0)
            return new RpcException(new Status(StatusCode.Internal, "Unknown error."));

        var first = errors[0];
        var statusCode = first.Type switch
        {
            ErrorType.NotFound     => StatusCode.NotFound,
            ErrorType.Validation   => StatusCode.InvalidArgument,
            ErrorType.Conflict     => StatusCode.AlreadyExists,
            ErrorType.Unauthorized => StatusCode.PermissionDenied,
            ErrorType.Forbidden    => StatusCode.PermissionDenied,
            _                      => StatusCode.Internal
        };

        var message = string.Join("; ", errors.Select(e => e.Description));
        return new RpcException(new Status(statusCode, message));
    }
}
