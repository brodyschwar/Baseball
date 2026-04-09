using Baseball.Contracts.Stadium.V1;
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

    public static bool IsValidCalendarDate(this Date? date)
    {
        if (date is null or { Year: 0, Month: 0, Day: 0 }) return true;
        return DateOnly.TryParseExact(
            $"{date.Year:0000}-{date.Month:00}-{date.Day:00}",
            "yyyy-MM-dd",
            out _);
    }
}
