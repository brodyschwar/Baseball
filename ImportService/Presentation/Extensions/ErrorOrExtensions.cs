using ErrorOr;
using Microsoft.AspNetCore.Http;

namespace ImportService.Presentation.Extensions;

public static class ErrorOrExtensions
{
    public static IResult ToHttpResult<T>(this ErrorOr<T> result, Func<T, IResult> onSuccess)
    {
        if (!result.IsError)
            return onSuccess(result.Value);

        var first = result.FirstError;
        return first.Type switch
        {
            ErrorType.NotFound     => Results.NotFound(new { error = first.Description }),
            ErrorType.Validation   => Results.BadRequest(new
            {
                errors = result.Errors.Select(e => new { field = e.Code, message = e.Description })
            }),
            ErrorType.Conflict     => Results.Conflict(new { error = first.Description }),
            ErrorType.Unauthorized => Results.Unauthorized(),
            ErrorType.Failure      => Results.UnprocessableEntity(new { error = first.Description }),
            // ErrorType.Unexpected and any future types → 500.
            // Note: logging here requires an ILogger parameter; refactor to instance-based if observability becomes a requirement.
            _ => Results.Problem(first.Description, statusCode: 500),
        };
    }

    public static IResult ToHttpResult(this ErrorOr<Success> result, IResult successResult)
    {
        if (!result.IsError) return successResult;

        var first = result.FirstError;
        return first.Type switch
        {
            ErrorType.NotFound     => Results.NotFound(new { error = first.Description }),
            ErrorType.Validation   => Results.BadRequest(new
            {
                errors = result.Errors.Select(e => new { field = e.Code, message = e.Description })
            }),
            ErrorType.Conflict     => Results.Conflict(new { error = first.Description }),
            ErrorType.Unauthorized => Results.Unauthorized(),
            ErrorType.Failure      => Results.UnprocessableEntity(new { error = first.Description }),
            _ => Results.Problem(first.Description, statusCode: 500),
        };
    }
}
