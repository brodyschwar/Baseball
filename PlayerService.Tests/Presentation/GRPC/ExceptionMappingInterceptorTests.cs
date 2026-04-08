using Grpc.Core;
using Moq;
using NUnit.Framework;
using PlayerService.Domain;
using PlayerService.Presentation.GRPC;

namespace PlayerService.Tests.Presentation.GRPC;

[TestFixture]
public class ExceptionMappingInterceptorTests
{
    private ExceptionMappingInterceptor _sut;

    [SetUp]
    public void SetUp()
    {
        _sut = new ExceptionMappingInterceptor();
    }

    [Test]
    public async Task UnaryServerHandler_ShouldReturnResponse_WhenNoException()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;
        var expectedResponse = "Success";
        
        // Act
        var result = await _sut.UnaryServerHandler(request, context, (req, ctx) => Task.FromResult(expectedResponse));

        // Assert
        Assert.That(result, Is.EqualTo(expectedResponse));
    }

    [Test]
    public void UnaryServerHandler_ShouldThrowRpcException_WhenDomainExceptionIsThrown()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;
        var domainException = new DomainException("Invalid state");

        // Act & Assert
        var ex = Assert.ThrowsAsync<RpcException>(() => 
            _sut.UnaryServerHandler<object, string>(request, context, (req, ctx) => throw domainException));
        
        Assert.That(ex.StatusCode, Is.EqualTo(StatusCode.InvalidArgument));
        Assert.That(ex.Status.Detail, Is.EqualTo("Invalid state"));
    }

    [Test]
    public void UnaryServerHandler_ShouldNotCatchOtherExceptions()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;
        var otherException = new Exception("Generic error");

        // Act & Assert
        var ex = Assert.ThrowsAsync<Exception>(() => 
            _sut.UnaryServerHandler<object, string>(request, context, (req, ctx) => throw otherException));
        
        Assert.That(ex.Message, Is.EqualTo("Generic error"));
    }
}
