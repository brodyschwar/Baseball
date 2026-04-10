using Baseball.Contracts.Stadium.V1;
using ErrorOr;
using Grpc.Core;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Queries;

namespace SeasonService.Infrastructure.Queries;

public class WasStadiumActiveOnQueryHandler(
    StadiumQueryService.StadiumQueryServiceClient _client)
    : IQueryHandler<WasStadiumActiveOnQuery, bool>
{
    public async Task<ErrorOr<bool>> HandleAsync(
        WasStadiumActiveOnQuery query, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.WasStadiumActiveOnAsync(
                new WasStadiumActiveOnRequest
                {
                    StadiumId = query.StadiumId.Value.ToString(),
                    Date      = new Date
                    {
                        Year  = query.Date.Year,
                        Month = query.Date.Month,
                        Day   = query.Date.Day
                    }
                },
                cancellationToken: cancellationToken);

            return response.WasActive;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            return Error.NotFound("Stadium.NotFound",
                $"Stadium {query.StadiumId.Value} was not found.");
        }
        catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            return Error.Failure("StadiumService.Unavailable", ex.Status.Detail);
        }
    }
}
