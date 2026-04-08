namespace StadiumService.Domain;

/// <summary>
/// Stable string discriminator attached to a domain event class for outbox serialization.
/// The value MUST match the corresponding constant in
/// <c>Baseball.Contracts.Stadium.Events.StadiumEventTypes</c> and MUST NOT change once
/// published, since downstream consumers match on it.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class OutboxEventTypeAttribute(string value) : Attribute
{
    public string Value { get; } = value;
}
