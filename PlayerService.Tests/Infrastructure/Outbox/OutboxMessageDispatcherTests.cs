using Baseball.Messaging.Conventions;
using Baseball.Messaging.Envelope;
using Baseball.Messaging.Producer;
using ErrorOr;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using PlayerService.Infrastructure.Abstractions.Outbox;
using PlayerService.Infrastructure.Outbox;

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
        _dispatcher = new OutboxMessageDispatcher(
            _routeRegistryMock.Object,
            _publisherMock.Object,
            NullLogger<OutboxMessageDispatcher>.Instance);
    }

    [Test]
    public async Task TestDispatchAsync_WhenRouteFound_DelegatesToRoute()
    {
        var message = new OutboxMessage(Guid.NewGuid(), "test.type", "{}", DateTimeOffset.UtcNow);
        var routeMock = new Mock<IOutboxRoute>();
        var route = routeMock.Object;

        _routeRegistryMock.Setup(r => r.TryGetRoute(message.EventType, out route))
            .Returns(true);

        routeMock.Setup(r => r.PublishAsync(message, _publisherMock.Object, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _dispatcher.DispatchAsync(message);

        Assert.That(result.IsError, Is.False);
        routeMock.Verify(
            r => r.PublishAsync(message, _publisherMock.Object, It.IsAny<CancellationToken>()),
            Times.Once);
        _publisherMock.Verify(
            p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<KafkaEnvelope<OutboxDeadLetter>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task TestDispatchAsync_WhenRouteFoundButRouteFails_PropagatesErrorAndDoesNotDeadLetter()
    {
        var message = new OutboxMessage(Guid.NewGuid(), "test.type", "{}", DateTimeOffset.UtcNow);
        var routeMock = new Mock<IOutboxRoute>();
        var route = routeMock.Object;
        var publishError = Error.Failure("Route.Publish", "broker unavailable");

        _routeRegistryMock.Setup(r => r.TryGetRoute(message.EventType, out route))
            .Returns(true);

        routeMock.Setup(r => r.PublishAsync(message, _publisherMock.Object, It.IsAny<CancellationToken>()))
            .ReturnsAsync(publishError);

        var result = await _dispatcher.DispatchAsync(message);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(publishError));
        _publisherMock.Verify(
            p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<KafkaEnvelope<OutboxDeadLetter>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task TestDispatchAsync_WhenRouteNotFound_PublishesToDlqAndReturnsSuccess()
    {
        var message = new OutboxMessage(Guid.NewGuid(), "unknown.type", "{\"x\":1}", DateTimeOffset.UtcNow);
        IOutboxRoute? route = null;

        _routeRegistryMock.Setup(r => r.TryGetRoute(message.EventType, out route))
            .Returns(false);

        _publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<KafkaEnvelope<OutboxDeadLetter>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _dispatcher.DispatchAsync(message);

        Assert.That(result.IsError, Is.False);
        _publisherMock.Verify(
            p => p.PublishAsync(
                TopicNames.OutboxDlq.Players,
                It.IsAny<string>(),
                It.Is<KafkaEnvelope<OutboxDeadLetter>>(e =>
                    e.EventId == message.Id
                    && e.Payload.OriginalMessageId == message.Id
                    && e.Payload.OriginalEventType == message.EventType
                    && e.Payload.OriginalPayload == message.Payload
                    && e.Payload.OriginalOccurredAt == message.OccurredAt
                    && e.Payload.Reason.Contains(message.EventType)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
