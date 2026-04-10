using Baseball.Contracts.League.V1;
using ErrorOr;
using Grpc.Core;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using DivisionDetail = SeasonService.Application.Queries.DivisionDetail;

namespace SeasonService.Infrastructure.Queries;

public class GetDivisionQueryHandler(
    LeagueQueryService.LeagueQueryServiceClient _client)
    : IQueryHandler<GetDivisionQuery, DivisionDetail>
{
    public async Task<ErrorOr<DivisionDetail>> HandleAsync(
        GetDivisionQuery query, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.GetDivisionByIdAsync(
                new GetDivisionByIdRequest { DivisionId = query.DivisionId.Value.ToString() },
                cancellationToken: cancellationToken);

            var d = response.Division;
            return new DivisionDetail(
                DivisionId.From(Guid.Parse(d.DivisionId)),
                ConferenceId.From(Guid.Parse(d.ConferenceId)),
                LeagueId.From(Guid.Parse(d.LeagueId)));
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            return Error.NotFound("Division.NotFound",
                $"Division {query.DivisionId.Value} was not found.");
        }
        catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            return Error.Failure("LeagueService.Unavailable", ex.Status.Detail);
        }
    }
}
