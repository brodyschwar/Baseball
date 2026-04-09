using Baseball.Contracts.League.V1;
using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Infrastructure.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LeagueService.Presentation.GRPC.League.GetLeagueByExternalId;

public class GetLeagueByExternalIdQueryHandler(
    ILeagueDbQueryContext _db)
    : IQueryHandler<GetLeagueByExternalIdQuery, GetLeagueByExternalIdResponse>
{
    public async Task<ErrorOr<GetLeagueByExternalIdResponse>> HandleAsync(
        GetLeagueByExternalIdQuery query, CancellationToken cancellationToken = default)
    {
        var row = await _db.LeagueExternalIds
            .FirstOrDefaultAsync(
                e => e.Source == (int)query.Source && e.Value == query.Value,
                cancellationToken);

        if (row is null)
            return Error.NotFound("League.ExternalIdNotFound",
                $"No league found with source {query.Source} and value '{query.Value}'.");

        return new GetLeagueByExternalIdResponse { LeagueId = row.LeagueId.ToString() };
    }
}
