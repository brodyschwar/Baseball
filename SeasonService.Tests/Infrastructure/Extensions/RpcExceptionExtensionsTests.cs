using ErrorOr;
using Grpc.Core;
using SeasonService.Infrastructure.Extensions;

namespace SeasonServiceTests.Infrastructure.Extensions;

[TestFixture]
public class RpcExceptionExtensionsTests
{
    // -------------------------------------------------------------------------
    // Status-code → ErrorType mapping
    // -------------------------------------------------------------------------

    [Test]
    public void ToError_NotFound_ReturnsNotFoundError()
    {
        var ex = new RpcException(new Status(StatusCode.NotFound, "detail"));

        var error = ex.ToError();

        Assert.That(error.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public void ToError_AlreadyExists_ReturnsConflictError()
    {
        var ex = new RpcException(new Status(StatusCode.AlreadyExists, "detail"));

        var error = ex.ToError();

        Assert.That(error.Type, Is.EqualTo(ErrorType.Conflict));
    }

    [Test]
    public void ToError_InvalidArgument_ReturnsValidationError()
    {
        var ex = new RpcException(new Status(StatusCode.InvalidArgument, "detail"));

        var error = ex.ToError();

        Assert.That(error.Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public void ToError_PermissionDenied_ReturnsForbiddenError()
    {
        var ex = new RpcException(new Status(StatusCode.PermissionDenied, "detail"));

        var error = ex.ToError();

        Assert.That(error.Type, Is.EqualTo(ErrorType.Forbidden));
    }

    [Test]
    public void ToError_Unauthenticated_ReturnsUnauthorizedError()
    {
        var ex = new RpcException(new Status(StatusCode.Unauthenticated, "detail"));

        var error = ex.ToError();

        Assert.That(error.Type, Is.EqualTo(ErrorType.Unauthorized));
    }

    [Test]
    public void ToError_Unavailable_ReturnsFailureError()
    {
        var ex = new RpcException(new Status(StatusCode.Unavailable, "detail"));

        var error = ex.ToError();

        Assert.That(error.Type, Is.EqualTo(ErrorType.Failure));
    }

    [Test]
    public void ToError_DeadlineExceeded_ReturnsFailureError()
    {
        var ex = new RpcException(new Status(StatusCode.DeadlineExceeded, "detail"));

        var error = ex.ToError();

        Assert.That(error.Type, Is.EqualTo(ErrorType.Failure));
    }

    [Test]
    [TestCase(StatusCode.Internal)]
    [TestCase(StatusCode.Unknown)]
    [TestCase(StatusCode.Cancelled)]
    [TestCase(StatusCode.ResourceExhausted)]
    public void ToError_UnmappedStatusCodes_ReturnsFailureError(StatusCode statusCode)
    {
        var ex = new RpcException(new Status(statusCode, "detail"));

        var error = ex.ToError();

        Assert.That(error.Type, Is.EqualTo(ErrorType.Failure));
    }

    // -------------------------------------------------------------------------
    // Service prefix in error code
    // -------------------------------------------------------------------------

    [Test]
    public void ToError_WithServicePrefix_UsesPrefix()
    {
        var ex = new RpcException(new Status(StatusCode.NotFound, "detail"));

        var error = ex.ToError("LeagueService");

        Assert.That(error.Code, Is.EqualTo("LeagueService.NotFound"));
    }

    [Test]
    public void ToError_WithoutServicePrefix_UsesExternalServiceDefault()
    {
        var ex = new RpcException(new Status(StatusCode.NotFound, "detail"));

        var error = ex.ToError();

        Assert.That(error.Code, Is.EqualTo("ExternalService.NotFound"));
    }

    [Test]
    public void ToError_UnmappedStatus_IncludesStatusCodeInDescription()
    {
        var ex = new RpcException(new Status(StatusCode.Internal, "something went wrong"));

        var error = ex.ToError("SomeService");

        Assert.That(error.Code, Is.EqualTo("SomeService.Unexpected"));
        Assert.That(error.Description, Does.Contain("Internal"));
        Assert.That(error.Description, Does.Contain("something went wrong"));
    }

    // -------------------------------------------------------------------------
    // Status detail is preserved in error description
    // -------------------------------------------------------------------------

    [Test]
    [TestCase(StatusCode.NotFound)]
    [TestCase(StatusCode.AlreadyExists)]
    [TestCase(StatusCode.InvalidArgument)]
    [TestCase(StatusCode.PermissionDenied)]
    [TestCase(StatusCode.Unauthenticated)]
    [TestCase(StatusCode.Unavailable)]
    [TestCase(StatusCode.DeadlineExceeded)]
    public void ToError_MappedStatusCodes_PreservesStatusDetailInDescription(StatusCode statusCode)
    {
        const string detail = "meaningful error message from sibling service";
        var ex = new RpcException(new Status(statusCode, detail));

        var error = ex.ToError();

        Assert.That(error.Description, Is.EqualTo(detail));
    }
}
