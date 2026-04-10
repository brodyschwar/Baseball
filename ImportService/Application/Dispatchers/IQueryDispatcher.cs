using ErrorOr;
using ImportService.Application.Abstractions.Messaging;

namespace ImportService.Application.Dispatchers;

public interface IQueryDispatcher
{
    Task<ErrorOr<TResponse>> DispatchAsync<TResponse>(
        IQuery<TResponse> query,
        CancellationToken cancellationToken = default) where TResponse : notnull;
}
