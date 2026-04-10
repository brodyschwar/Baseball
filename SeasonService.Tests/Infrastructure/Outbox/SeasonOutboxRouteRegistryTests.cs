using System.Reflection;
using SeasonService.Domain;
using SeasonService.Domain.Events;
using SeasonService.Infrastructure.Outbox;

namespace SeasonServiceTests.Infrastructure.Outbox;

[TestFixture]
public class SeasonOutboxRouteRegistryTests
{
    private SeasonOutboxRouteRegistry _registry = null!;

    [SetUp]
    public void SetUp()
    {
        _registry = new SeasonOutboxRouteRegistry();
    }

    /// <summary>
    /// Reflection-based safety net: if a new domain event is added with
    /// <see cref="OutboxEventTypeAttribute"/> but its route is omitted from the registry,
    /// this test fails at CI time rather than silently dead-lettering events in production.
    /// </summary>
    [Test]
    public void AllDomainEventsWithOutboxEventTypeAttribute_HaveRegisteredRoute()
    {
        var domainAssembly = typeof(SeasonCreated).Assembly;
        var eventTypes = domainAssembly.GetTypes()
            .Where(t => t.GetCustomAttribute<OutboxEventTypeAttribute>() is not null)
            .ToList();

        Assert.That(eventTypes, Is.Not.Empty,
            "Expected to find at least one domain event type decorated with [OutboxEventType].");

        foreach (var type in eventTypes)
        {
            var discriminator = type.GetCustomAttribute<OutboxEventTypeAttribute>()!.Value;
            var found = _registry.TryGetRoute(discriminator, out _);
            Assert.That(found, Is.True,
                $"Domain event '{type.Name}' (discriminator='{discriminator}') has no registered " +
                $"route in {nameof(SeasonOutboxRouteRegistry)}. Add it to the constructor dictionary.");
        }
    }

    [Test]
    public void TryGetRoute_WhenEventTypeIsUnknown_ReturnsFalse()
    {
        var found = _registry.TryGetRoute("unknown.event-type", out var route);

        Assert.That(found, Is.False);
        Assert.That(route, Is.Null);
    }
}
