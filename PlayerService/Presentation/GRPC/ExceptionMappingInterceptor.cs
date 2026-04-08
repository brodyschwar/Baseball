using Grpc.Core;
using Grpc.Core.Interceptors;
using PlayerService.Domain;

namespace PlayerService.Presentation.GRPC;

/// <summary>
/// Maps uncaught <see cref="DomainException"/>s thrown out of an aggregate (invariant
/// violations) to gRPC <c>INVALID_ARGUMENT</c>. Expected business failures should flow
/// through <c>ErrorOr</c> instead and be translated by <c>ErrorOrToRpcException</c>.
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
    }
}
