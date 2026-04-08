using ErrorOr;
using Grpc.Core;
using NUnit.Framework;
using PlayerService.Presentation.Extensions;

namespace PlayerService.Tests.Presentation.Extensions;

[TestFixture]
public class ErrorOrToRpcExceptionTests
{
    [Test]
    [TestCase(ErrorType.NotFound, StatusCode.NotFound)]
    [TestCase(ErrorType.Validation, StatusCode.InvalidArgument)]
    [TestCase(ErrorType.Conflict, StatusCode.AlreadyExists)]
    [TestCase(ErrorType.Unauthorized, StatusCode.PermissionDenied)]
    [TestCase(ErrorType.Forbidden, StatusCode.PermissionDenied)]
    [TestCase(ErrorType.Failure, StatusCode.Internal)]
    [TestCase(ErrorType.Unexpected, StatusCode.Internal)]
    public void ToRpcException_ShouldMapCorrectStatusCode(ErrorType errorType, StatusCode expectedStatusCode)
    {
        var errors = new List<Error> { Error.Custom((int)errorType, "code", "description") };
        
        var exception = errors.ToRpcException();
        
        Assert.That(exception.StatusCode, Is.EqualTo(expectedStatusCode));
    }

    [Test]
    public void ToRpcException_ShouldCombineMessages()
    {
        var errors = new List<Error>
        {
            Error.Validation("Error1", "Description 1"),
            Error.Validation("Error2", "Description 2")
        };

        var exception = errors.ToRpcException();

        Assert.That(exception.Status.Detail, Is.EqualTo("Description 1; Description 2"));
    }
}
