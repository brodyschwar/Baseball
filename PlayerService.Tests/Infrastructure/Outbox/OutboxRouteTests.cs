using System.Text.Json;
using Baseball.Messaging.Envelope;
using Baseball.Messaging.Producer;
using ErrorOr;
using Moq;
using PlayerService.Infrastructure.Abstractions.Outbox;
using PlayerService.Infrastructure.Outbox;
using NUnit.Framework;

namespace PlayerService.Tests.Infrastructure.Outbox;

[TestFixture]
public class OutboxRouteTests
{
    public record TestEvent(string PlayerId, string Data);

    [Test]
    public async Task PublishAsync_WhenPayloadIsValid_ShouldPublishEnvelope()
    {
        // Arrange
        var topic = "test.topic";
        var partitionKeySelector = (TestEvent e) => e.PlayerId;
        var route = new OutboxRoute<TestEvent>(topic, partitionKeySelector);
        
        var message = new OutboxMessage(
            Guid.NewGuid(), 
            "test.type", 
            JsonSerializer.Serialize(new TestEvent("p1", "some data")), 
            DateTimeOffset.UtcNow);
            
        var publisherMock = new Mock<IEventPublisher>();

        // Act
        var result = await route.PublishAsync(message, publisherMock.Object);

        // Assert
        Assert.That(result.IsError, Is.False);
        publisherMock.Verify(p => p.PublishAsync(
            topic, 
            "p1", 
            It.Is<KafkaEnvelope<TestEvent>>(e => 
                e.EventType == message.EventType &&
                e.EventId == message.Id &&
                e.Payload.Data == "some data"), 
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task PublishAsync_WhenPayloadIsInvalidJson_ShouldReturnFailure()
    {
        // Arrange
        var route = new OutboxRoute<TestEvent>("topic", e => e.PlayerId);
        var message = new OutboxMessage(Guid.NewGuid(), "test.type", "invalid-json", DateTimeOffset.UtcNow);
        var publisherMock = new Mock<IEventPublisher>();

        // Act
        var result = await route.PublishAsync(message, publisherMock.Object);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Description, Contains.Substring("not valid JSON"));
    }

    [Test]
    public async Task PublishAsync_WhenPayloadIsNull_ShouldReturnFailure()
    {
        // Arrange
        var route = new OutboxRoute<TestEvent>("topic", e => e.PlayerId);
        var message = new OutboxMessage(Guid.NewGuid(), "test.type", "null", DateTimeOffset.UtcNow);
        var publisherMock = new Mock<IEventPublisher>();

        // Act
        var result = await route.PublishAsync(message, publisherMock.Object);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Description, Contains.Substring("was null"));
    }
}
