using ErrorOr;
using ImportService.Application.Abstractions.Messaging;

namespace ImportService.Application.Dispatchers;

public interface ICommandDispatcher
{
    Task<ErrorOr<TResponse>> DispatchAsync<TResponse>(
        ICommand<TResponse> command,
        CancellationToken cancellationToken = default);

    Task<ErrorOr<Success>> DispatchAsync(
        ICommand command,
        CancellationToken cancellationToken = default);
}
