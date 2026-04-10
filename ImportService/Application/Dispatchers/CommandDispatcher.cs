using ErrorOr;
using FluentValidation;
using ImportService.Application.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace ImportService.Application.Dispatchers;

public class CommandDispatcher(IServiceProvider serviceProvider) : ICommandDispatcher
{
    public async Task<ErrorOr<TResponse>> DispatchAsync<TResponse>(
        ICommand<TResponse> command,
        CancellationToken cancellationToken = default)
    {
        var validationErrors = await ValidateAsync(command, cancellationToken);
        if (validationErrors is not null) return validationErrors;

        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResponse));
        dynamic handler = serviceProvider.GetRequiredService(handlerType);
        return await handler.HandleAsync((dynamic)command, cancellationToken);
    }

    public async Task<ErrorOr<Success>> DispatchAsync(
        ICommand command,
        CancellationToken cancellationToken = default)
    {
        var validationErrors = await ValidateAsync(command, cancellationToken);
        if (validationErrors is not null)
            return validationErrors.Select(e => (Error)e).ToList();

        var handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());
        dynamic handler = serviceProvider.GetRequiredService(handlerType);
        return await handler.HandleAsync((dynamic)command, cancellationToken);
    }

    private async Task<List<Error>?> ValidateAsync(object command, CancellationToken cancellationToken)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(command.GetType());
        if (serviceProvider.GetService(validatorType) is not IValidator validator)
            return null;

        var context = new ValidationContext<object>(command);
        var result = await validator.ValidateAsync(context, cancellationToken);
        if (result.IsValid) return null;

        return result.Errors
            .Select(e => Error.Validation(e.PropertyName, e.ErrorMessage))
            .ToList();
    }
}
