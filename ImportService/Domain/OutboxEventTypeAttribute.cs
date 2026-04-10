namespace ImportService.Domain;

/// <summary>
/// Stable string discriminator attached to a domain event class.
/// Kept for consistency with other services; no outbox table or Kafka publishing in ImportService.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class OutboxEventTypeAttribute(string value) : Attribute
{
    public string Value { get; } = value;
}
