using ErrorOr;
using LeagueService.Domain;

namespace LeagueService.Infrastructure.Abstractions.Outbox;

public interface IOutboxWriter
{
    ErrorOr<Success> Write(IDomainEvent domainEvent);
}
