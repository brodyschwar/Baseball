using System.Text.Json;
using Moq;
using PlayerService.Domain;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Abstractions.Outbox;
using PlayerService.Infrastructure.Persistence;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace PlayerService.Tests.Infrastructure.Outbox;

[TestFixture]
public class OutboxWriterTests
{
    private Mock<IPlayerDbContext> _contextMock;
    private Mock<IOutboxEventMapper> _mapperMock;
    private OutboxWriter _writer;

    [SetUp]
    public void SetUp()
    {
        _contextMock = new Mock<IPlayerDbContext>();
        _mapperMock = new Mock<IOutboxEventMapper>();
        _writer = new OutboxWriter(_contextMock.Object, _mapperMock.Object);
        
        // Setup DbSet mock
        var mockSet = new Mock<DbSet<OutboxMessagePersistenceModel>>();
        _contextMock.Setup(c => c.OutboxMessages).Returns(mockSet.Object);
    }

    [OutboxEventType("test.event")]
    private class TestDomainEvent : IDomainEvent
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    }

    private class MissingAttributeEvent : IDomainEvent
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    }

    public record TestContract(string Data);

    [Test]
    public void Write_WhenEventHasAttribute_ShouldStageOutboxMessage()
    {
        // Arrange
        var domainEvent = new TestDomainEvent();
        var contract = new TestContract("some data");
        _mapperMock.Setup(m => m.ToContract(domainEvent)).Returns(contract);

        // Act
        var result = _writer.Write(domainEvent);

        // Assert
        Assert.That(result.IsError, Is.False);
        _contextMock.Verify(c => c.OutboxMessages.Add(It.Is<OutboxMessagePersistenceModel>(m =>
            m.EventType == "test.event" &&
            m.Payload == JsonSerializer.Serialize(contract, typeof(TestContract)) &&
            m.OccurredAt == domainEvent.OccurredAt
        )), Times.Once);
    }

    [Test]
    public void Write_WhenEventIsMissingAttribute_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var domainEvent = new MissingAttributeEvent();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => _writer.Write(domainEvent));
    }

    [Test]
    public void Write_ShouldCacheDiscriminator()
    {
        // Arrange
        var domainEvent = new TestDomainEvent();
        _mapperMock.Setup(m => m.ToContract(domainEvent)).Returns(new TestContract("data"));

        // Act
        _writer.Write(domainEvent);
        _writer.Write(domainEvent);

        // Assert
        // We can't directly check the private cache, but we can verify it doesn't crash on repeated calls.
        _contextMock.Verify(c => c.OutboxMessages.Add(It.IsAny<OutboxMessagePersistenceModel>()), Times.Exactly(2));
    }
}
