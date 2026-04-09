using ErrorOr;
using SeasonService.Domain;

namespace SeasonService.Infrastructure.Abstractions.Outbox;

public interface IOutboxWriter
{
    ErrorOr<Success> Write(IDomainEvent domainEvent);
}
