using ErrorOr;
using PlayerService.Domain;

namespace PlayerService.Infrastructure.Abstractions.Outbox;

public interface IOutboxWriter
{
    ErrorOr<Success> Write(IDomainEvent domainEvent);
}
