using StadiumService.Domain;

namespace StadiumService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Maps an internal domain event to its public contract type so the outbox writer
/// can serialize it for downstream Kafka consumers.
/// </summary>
public interface IOutboxEventMapper
{
    object ToContract(IDomainEvent domainEvent);
}
