using ErrorOr;

namespace StadiumService.Application.Abstractions.Messaging;

public interface IQueryHandler<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
    where TResponse : notnull
{
    Task<ErrorOr<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
