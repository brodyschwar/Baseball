using Baseball.Contracts.Team.V1;
using ErrorOr;
using Grpc.Core;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Queries;

namespace SeasonService.Infrastructure.Queries;

public class TeamExistsQueryHandler(
    TeamQueryService.TeamQueryServiceClient _client)
    : IQueryHandler<TeamExistsQuery, bool>
{
    public async Task<ErrorOr<bool>> HandleAsync(
        TeamExistsQuery query, CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.GetTeamByIdAsync(
                new GetTeamByIdRequest { TeamId = query.TeamId.Value.ToString() },
                cancellationToken: cancellationToken);

            return true;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            return false;
        }
        catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            return Error.Failure("TeamService.Unavailable", ex.Status.Detail);
        }
    }
}
