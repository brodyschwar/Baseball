using ErrorOr;
using Grpc.Core;
using SeasonService.Presentation.Extensions;

namespace SeasonServiceTests.Presentation.Extensions;

[TestFixture]
public class ErrorOrToRpcExceptionTests
{
    // ── Empty list guard (CR-017) ─────────────────────────────────────────────

    [Test]
    public void ToRpcException_WhenErrorListIsEmpty_ReturnsInternalStatus()
    {
        var result = new List<Error>().ToRpcException();

        Assert.That(result.StatusCode, Is.EqualTo(StatusCode.Internal));
        Assert.That(result.Status.Detail, Is.EqualTo("Unknown error."));
    }

    // ── Status code mapping ───────────────────────────────────────────────────

    [Test]
    public void ToRpcException_WhenNotFound_ReturnsNotFoundStatus()
    {
        var errors = new List<Error> { Error.NotFound("X.NotFound", "not found") };

        var result = errors.ToRpcException();

        Assert.That(result.StatusCode, Is.EqualTo(StatusCode.NotFound));
    }

    [Test]
    public void ToRpcException_WhenValidation_ReturnsInvalidArgumentStatus()
    {
        var errors = new List<Error> { Error.Validation("X.Invalid", "bad input") };

        var result = errors.ToRpcException();

        Assert.That(result.StatusCode, Is.EqualTo(StatusCode.InvalidArgument));
    }

    [Test]
    public void ToRpcException_WhenConflict_ReturnsAlreadyExistsStatus()
    {
        var errors = new List<Error> { Error.Conflict("X.Conflict", "already exists") };

        var result = errors.ToRpcException();

        Assert.That(result.StatusCode, Is.EqualTo(StatusCode.AlreadyExists));
    }

    [Test]
    public void ToRpcException_WhenUnauthorized_ReturnsPermissionDeniedStatus()
    {
        var errors = new List<Error> { Error.Unauthorized("X.Unauthorized", "not allowed") };

        var result = errors.ToRpcException();

        Assert.That(result.StatusCode, Is.EqualTo(StatusCode.PermissionDenied));
    }

    [Test]
    public void ToRpcException_WhenFailure_ReturnsInternalStatus()
    {
        var errors = new List<Error> { Error.Failure("X.Failure", "something went wrong") };

        var result = errors.ToRpcException();

        Assert.That(result.StatusCode, Is.EqualTo(StatusCode.Internal));
    }

    // ── Message aggregation ───────────────────────────────────────────────────

    [Test]
    public void ToRpcException_WhenMultipleErrors_JoinsDescriptionsWithSemicolon()
    {
        var errors = new List<Error>
        {
            Error.Validation("X.A", "first error"),
            Error.Validation("X.B", "second error")
        };

        var result = errors.ToRpcException();

        Assert.That(result.Status.Detail, Is.EqualTo("first error; second error"));
    }

    [Test]
    public void ToRpcException_StatusCodeDerivedFromFirstError()
    {
        var errors = new List<Error>
        {
            Error.NotFound("X.NotFound", "primary"),
            Error.Conflict("X.Conflict", "secondary")
        };

        var result = errors.ToRpcException();

        Assert.That(result.StatusCode, Is.EqualTo(StatusCode.NotFound));
    }
}
