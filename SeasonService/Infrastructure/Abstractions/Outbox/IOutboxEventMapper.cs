using SeasonService.Domain;

namespace SeasonService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Translates a domain event to its public integration-event contract object.
/// The returned object is serialized to JSON by the <c>OutboxWriter</c> and stored
/// in the <c>outbox_messages</c> table. The concrete implementation lives in
/// <c>Application/Mappers/</c> and is registered in Phase 5.
/// </summary>
public interface IOutboxEventMapper
{
    object ToContract(IDomainEvent domainEvent);
}
