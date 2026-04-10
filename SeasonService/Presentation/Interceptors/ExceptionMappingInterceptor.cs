using Grpc.Core;
using Grpc.Core.Interceptors;
using SeasonService.Domain;

namespace SeasonService.Presentation.Interceptors;

/// <summary>
/// Maps well-known exceptions to appropriate gRPC status codes.
/// <list type="bullet">
/// <item><see cref="DomainException"/> → <c>INVALID_ARGUMENT</c> (aggregate invariant violation)</item>
/// <item><see cref="ArgumentException"/> / <see cref="ArgumentOutOfRangeException"/> → <c>INVALID_ARGUMENT</c></item>
/// <item><see cref="FormatException"/> → <c>INVALID_ARGUMENT</c></item>
/// <item>All other exceptions → <c>INTERNAL</c> with no detail exposed to the caller</item>
/// </list>
/// Expected business failures flow through <c>ErrorOr</c> and are translated by <c>ErrorOrToRpcException</c>.
/// </summary>
public sealed class ExceptionMappingInterceptor : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (DomainException ex)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
        catch (ArgumentException ex)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
        catch (FormatException ex)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
        catch (Exception ex) when (ex is not RpcException)
        {
            throw new RpcException(new Status(StatusCode.Internal, "An internal error occurred."));
        }
    }
}
