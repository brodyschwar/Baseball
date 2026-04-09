using FluentValidation;
using Grpc.Core;

namespace StadiumService.Presentation.Extensions;

public static class ValidationExtensions
{
    /// <summary>Validates the request and throws <see cref="RpcException"/> on failure.</summary>
    public static void EnsureValid<T>(this IValidator<T> validator, T instance)
    {
        var result = validator.Validate(instance);
        if (result.IsValid) return;

        var message = string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
        throw new RpcException(new Status(StatusCode.InvalidArgument, message));
    }
}
