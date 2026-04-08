using PlayerService.Domain;

namespace PlayerService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Maps an internal domain event to its public contract type for outbox serialization.
/// The returned object is what gets serialized into the outbox payload.
/// </summary>
public interface IOutboxEventMapper
{
    object ToContract(IDomainEvent domainEvent);
}
