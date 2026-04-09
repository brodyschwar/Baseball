using ErrorOr;
using FluentValidation;

namespace TeamService.Presentation.Extensions;

public static class ValidationExtensions
{
    /// <summary>
    /// Validates the request and returns <see cref="Result.Success"/> on success, or a list
    /// of <see cref="Error.Validation"/> errors on failure. Callers use the returned
    /// <see cref="ErrorOr{T}"/> with <c>ToRpcException()</c> — the same path used for
    /// handler errors — so all error translation is in one place.
    /// </summary>
    public static ErrorOr<Success> ValidateRequest<T>(this IValidator<T> validator, T instance)
    {
        var result = validator.Validate(instance);
        if (result.IsValid) return Result.Success;

        return result.Errors
            .Select(e => Error.Validation(e.PropertyName, e.ErrorMessage))
            .ToList();
    }
}
