using Moq;
using PlayerService.Infrastructure.Outbox;
using PlayerService.Infrastructure.Abstractions.Outbox;
using Baseball.Messaging.Producer;
using ErrorOr;
using NUnit.Framework;

namespace PlayerService.Tests.Infrastructure.Outbox;

[TestFixture]
public class OutboxMessageDispatcherTests
{
    private Mock<IOutboxRouteRegistry> _routeRegistryMock;
    private Mock<IEventPublisher> _publisherMock;
    private OutboxMessageDispatcher _dispatcher;

    [SetUp]
    public void SetUp()
    {
        _routeRegistryMock = new Mock<IOutboxRouteRegistry>();
        _publisherMock = new Mock<IEventPublisher>();
        _dispatcher = new OutboxMessageDispatcher(_routeRegistryMock.Object, _publisherMock.Object);
    }

    [Test]
    public async Task DispatchAsync_WhenRouteFound_ShouldDelegateToRoute()
    {
        // Arrange
        var message = new OutboxMessage(Guid.NewGuid(), "test.type", "{}", DateTimeOffset.UtcNow);
        var routeMock = new Mock<IOutboxRoute>();
        var route = routeMock.Object;
        
        _routeRegistryMock.Setup(r => r.TryGetRoute(message.EventType, out route))
            .Returns(true);
            
        routeMock.Setup(r => r.PublishAsync(message, _publisherMock.Object, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        // Act
        var result = await _dispatcher.DispatchAsync(message);

        // Assert
        Assert.That(result.IsError, Is.False);
        routeMock.Verify(r => r.PublishAsync(message, _publisherMock.Object, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DispatchAsync_WhenRouteNotFound_ShouldReturnFailure()
    {
        // Arrange
        var message = new OutboxMessage(Guid.NewGuid(), "unknown.type", "{}", DateTimeOffset.UtcNow);
        IOutboxRoute? route = null;
        
        _routeRegistryMock.Setup(r => r.TryGetRoute(message.EventType, out route))
            .Returns(false);

        // Act
        var result = await _dispatcher.DispatchAsync(message);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Description, Contains.Substring("No route found"));
    }
}
