using ErrorOr;

namespace StadiumService.Application.Abstractions.Messaging;

public interface ICommandHandler<in TCommand> where TCommand : ICommand
{
    Task<ErrorOr<Success>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}

public interface ICommandHandler<in TCommand, TResponse> where TCommand : ICommand<TResponse>
{
    Task<ErrorOr<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}
