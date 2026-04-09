using ErrorOr;
using StadiumService.Domain;

namespace StadiumService.Infrastructure.Abstractions.Outbox;

/// <summary>
/// Stages an outbox row for a domain event in the EF Core change tracker.
/// The row is committed atomically with the aggregate mutations by the unit of work.
/// </summary>
public interface IOutboxWriter
{
    ErrorOr<Success> Write(IDomainEvent domainEvent);
}
