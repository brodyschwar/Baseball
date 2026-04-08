using ErrorOr;
using TeamService.Domain;

namespace TeamService.Infrastructure.Abstractions.Outbox;

public interface IOutboxWriter
{
    ErrorOr<Success> Write(IDomainEvent domainEvent);
}
