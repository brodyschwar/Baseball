using Moq;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Outbox;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using NUnit.Framework;
using Microsoft.EntityFrameworkCore;
using MockQueryable.Moq;

namespace PlayerService.Tests.Infrastructure.Outbox;

[TestFixture]
public class OutboxPollerTests
{
    private Mock<IPlayerDbContext> _contextMock;
    private OutboxPoller _poller;

    [SetUp]
    public void SetUp()
    {
        _contextMock = new Mock<IPlayerDbContext>();
        _poller = new OutboxPoller(_contextMock.Object);
    }

    [Test]
    public async Task FetchPendingAsync_ShouldReturnUnprocessedMessagesOrderedByOccurredAt()
    {
        // Arrange
        var messages = new List<OutboxMessagePersistenceModel>
        {
            new() { Id = Guid.NewGuid(), EventType = "b", OccurredAt = DateTimeOffset.UtcNow.AddMinutes(2), ProcessedAt = null },
            new() { Id = Guid.NewGuid(), EventType = "a", OccurredAt = DateTimeOffset.UtcNow.AddMinutes(1), ProcessedAt = null },
            new() { Id = Guid.NewGuid(), EventType = "c", OccurredAt = DateTimeOffset.UtcNow.AddMinutes(3), ProcessedAt = DateTimeOffset.UtcNow }
        };

        var mockDbSet = messages.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.OutboxMessages).Returns(mockDbSet.Object);

        // Act
        var result = await _poller.FetchPendingAsync(10);

        // Assert
        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result[0].EventType, Is.EqualTo("a"));
        Assert.That(result[1].EventType, Is.EqualTo("b"));
    }

    [Test]
    public async Task FetchPendingAsync_ShouldRespectBatchSize()
    {
        // Arrange
        var messages = new List<OutboxMessagePersistenceModel>
        {
            new() { Id = Guid.NewGuid(), EventType = "a", OccurredAt = DateTimeOffset.UtcNow.AddMinutes(1), ProcessedAt = null },
            new() { Id = Guid.NewGuid(), EventType = "b", OccurredAt = DateTimeOffset.UtcNow.AddMinutes(2), ProcessedAt = null }
        };

        var mockDbSet = messages.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.OutboxMessages).Returns(mockDbSet.Object);

        // Act
        var result = await _poller.FetchPendingAsync(1);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].EventType, Is.EqualTo("a"));
    }
}
