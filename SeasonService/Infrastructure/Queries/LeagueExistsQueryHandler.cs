using Baseball.Contracts.League.V1;
using ErrorOr;
using Grpc.Core;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Queries;

namespace SeasonService.Infrastructure.Queries;

public class LeagueExistsQueryHandler(
    LeagueQueryService.LeagueQueryServiceClient _client)
    : IQueryHandler<LeagueExistsQuery, bool>
{
    public async Task<ErrorOr<bool>> HandleAsync(
        LeagueExistsQuery query, CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.GetLeagueByIdAsync(
                new GetLeagueByIdRequest { LeagueId = query.LeagueId.Value.ToString() },
                cancellationToken: cancellationToken);

            return true;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            return false;
        }
        catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            return Error.Failure("LeagueService.Unavailable", ex.Status.Detail);
        }
    }
}
