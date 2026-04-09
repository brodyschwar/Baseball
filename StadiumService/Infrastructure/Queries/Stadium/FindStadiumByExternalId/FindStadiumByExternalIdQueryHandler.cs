using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Queries.Stadium.FindStadiumByExternalId;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Abstractions;

namespace StadiumService.Infrastructure.Queries.Stadium.FindStadiumByExternalId;

public class FindStadiumByExternalIdQueryHandler(IStadiumDbQueryContext _db)
    : IQueryHandler<FindStadiumByExternalIdQuery, FindStadiumByExternalIdResult>
{
    public async Task<ErrorOr<FindStadiumByExternalIdResult>> HandleAsync(
        FindStadiumByExternalIdQuery query, CancellationToken cancellationToken = default)
    {
        var sourceInt = (int)query.Source;
        var stadiumId = await _db.StadiumExternalIds
            .Where(e => e.Source == sourceInt && e.Value == query.Value)
            .Select(e => (Guid?)e.StadiumId)
            .FirstOrDefaultAsync(cancellationToken);

        return new FindStadiumByExternalIdResult(
            stadiumId.HasValue ? StadiumId.FromGuid(stadiumId.Value) : null);
    }
}
