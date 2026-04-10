using Grpc.Core;
using Moq;
using SeasonService.Domain;
using SeasonService.Presentation.Interceptors;

namespace SeasonServiceTests.Presentation.Interceptors;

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
    public async Task TestUnaryServerHandler_WhenNoException_ReturnsResponse()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;
        var expectedResponse = "Success";

        // Act
        var result = await _sut.UnaryServerHandler<object, string>(
            request,
            context,
            (req, ctx) => Task.FromResult(expectedResponse));

        // Assert
        Assert.That(result, Is.EqualTo(expectedResponse));
    }

    [Test]
    public void TestUnaryServerHandler_WhenDomainException_ThrowsInvalidArgument()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;

        // Act
        var ex = Assert.ThrowsAsync<RpcException>(() =>
            _sut.UnaryServerHandler<object, string>(
                request,
                context,
                (req, ctx) => throw new DomainException("invariant violated")));

        // Assert
        Assert.That(ex!.StatusCode, Is.EqualTo(StatusCode.InvalidArgument));
        Assert.That(ex.Status.Detail, Is.EqualTo("invariant violated"));
    }

    [Test]
    public void TestUnaryServerHandler_WhenArgumentException_ThrowsInvalidArgument()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;

        // Act
        var ex = Assert.ThrowsAsync<RpcException>(() =>
            _sut.UnaryServerHandler<object, string>(
                request,
                context,
                (req, ctx) => throw new ArgumentException("bad arg")));

        // Assert
        Assert.That(ex!.StatusCode, Is.EqualTo(StatusCode.InvalidArgument));
    }

    [Test]
    public void TestUnaryServerHandler_WhenArgumentOutOfRangeException_ThrowsInvalidArgument()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;

        // Act
        var ex = Assert.ThrowsAsync<RpcException>(() =>
            _sut.UnaryServerHandler<object, string>(
                request,
                context,
                (req, ctx) => throw new ArgumentOutOfRangeException("param", "out of range")));

        // Assert
        Assert.That(ex!.StatusCode, Is.EqualTo(StatusCode.InvalidArgument));
    }

    [Test]
    public void TestUnaryServerHandler_WhenFormatException_ThrowsInvalidArgument()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;

        // Act
        var ex = Assert.ThrowsAsync<RpcException>(() =>
            _sut.UnaryServerHandler<object, string>(
                request,
                context,
                (req, ctx) => throw new FormatException("bad format")));

        // Assert
        Assert.That(ex!.StatusCode, Is.EqualTo(StatusCode.InvalidArgument));
    }

    [Test]
    public void TestUnaryServerHandler_WhenGenericException_ThrowsInternal()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;

        // Act
        var ex = Assert.ThrowsAsync<RpcException>(() =>
            _sut.UnaryServerHandler<object, string>(
                request,
                context,
                (req, ctx) => throw new InvalidOperationException("unexpected")));

        // Assert
        Assert.That(ex!.StatusCode, Is.EqualTo(StatusCode.Internal));
        Assert.That(ex.Status.Detail, Is.EqualTo("An internal error occurred."));
    }

    [Test]
    public void TestUnaryServerHandler_WhenRpcException_PropagatesUnchanged()
    {
        // Arrange
        var request = new object();
        var context = new Mock<ServerCallContext>().Object;
        var originalRpcException = new RpcException(new Status(StatusCode.NotFound, "game not found"));

        // Act
        var ex = Assert.ThrowsAsync<RpcException>(() =>
            _sut.UnaryServerHandler<object, string>(
                request,
                context,
                (req, ctx) => throw originalRpcException));

        // Assert
        Assert.That(ex!.StatusCode, Is.EqualTo(StatusCode.NotFound));
        Assert.That(ex.Status.Detail, Is.EqualTo("game not found"));
    }
}
