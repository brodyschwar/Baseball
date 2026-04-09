using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using ErrorOr;
using TeamService.Domain;
using TeamService.Application.Abstractions.Outbox;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Abstractions.Outbox;
using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Persistence;

/// <summary>
/// Maps a domain event to its public contract type via <see cref="IOutboxEventMapper"/>,
/// serializes the contract to JSON, and stages an
/// <see cref="OutboxMessagePersistenceModel"/> row in the EF Core change tracker.
/// The row is committed atomically with all other domain mutations by the unit of work.
/// </summary>
public sealed class OutboxWriter(ITeamDbContext _context, IOutboxEventMapper _mapper) : IOutboxWriter
{
    private static readonly ConcurrentDictionary<Type, string> _discriminatorCache = new();

    public ErrorOr<Success> Write(IDomainEvent @event)
    {
        var concreteType = @event.GetType();
        var eventType = _discriminatorCache.GetOrAdd(concreteType, static t =>
            t.GetCustomAttribute<OutboxEventTypeAttribute>()?.Value
            ?? throw new InvalidOperationException(
                $"Domain event '{t.Name}' is missing [OutboxEventType(...)]. " +
                "All domain events must declare a stable outbox discriminator."));

        var contract = _mapper.ToContract(@event);

        var message = new OutboxMessagePersistenceModel
        {
            Id         = Guid.NewGuid(),
            EventType  = eventType,
            Payload    = JsonSerializer.Serialize(contract, contract.GetType()),
            OccurredAt = @event.OccurredAt
        };

        _context.OutboxMessages.Add(message);
        return Result.Success;
    }
}
