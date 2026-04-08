using Moq;
using PlayerService.Infrastructure.Outbox;
using PlayerService.Infrastructure.Abstractions.Outbox;
using NUnit.Framework;

namespace PlayerService.Tests.Infrastructure.Outbox;

[TestFixture]
public class PlayerOutboxRouteRegistryTests
{
    private PlayerOutboxRouteRegistry _registry;

    [SetUp]
    public void SetUp()
    {
        _registry = new PlayerOutboxRouteRegistry();
    }

    [TestCase("player.registered")]
    [TestCase("player.core-updated")]
    [TestCase("player.external-id-assigned")]
    [TestCase("player.external-id-removed")]
    [TestCase("player.alias-added")]
    [TestCase("player.alias-removed")]
    [TestCase("player.alias-promoted")]
    [TestCase("player.status-changed")]
    public void TryGetRoute_WhenEventTypeIsValid_ShouldReturnTrue(string eventType)
    {
        // Act
        var found = _registry.TryGetRoute(eventType, out var route);

        // Assert
        Assert.That(found, Is.True);
        Assert.That(route, Is.Not.Null);
    }

    [Test]
    public void TryGetRoute_WhenEventTypeIsUnknown_ShouldReturnFalse()
    {
        // Act
        var found = _registry.TryGetRoute("unknown.type", out var route);

        // Assert
        Assert.That(found, Is.False);
        Assert.That(route, Is.Null);
    }
}
