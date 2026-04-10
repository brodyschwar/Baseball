using Baseball.Contracts.League.V1;
using ErrorOr;
using Grpc.Core;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Extensions;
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

            if (!Guid.TryParse(d.DivisionId, out var divisionGuid) ||
                !Guid.TryParse(d.ConferenceId, out var conferenceGuid) ||
                !Guid.TryParse(d.LeagueId, out var leagueGuid))
            {
                return Error.Failure("LeagueService.MalformedResponse",
                    "LeagueService returned a malformed GUID in the division response.");
            }

            return new DivisionDetail(
                DivisionId.From(divisionGuid),
                ConferenceId.From(conferenceGuid),
                LeagueId.From(leagueGuid));
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            return Error.NotFound("Division.NotFound",
                $"Division {query.DivisionId.Value} was not found.");
        }
        catch (RpcException ex)
        {
            return ex.ToError("LeagueService");
        }
    }
}