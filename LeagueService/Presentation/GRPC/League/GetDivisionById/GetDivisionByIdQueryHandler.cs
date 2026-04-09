using Baseball.Contracts.League.V1;
using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Infrastructure.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LeagueService.Presentation.GRPC.League.GetDivisionById;

public class GetDivisionByIdQueryHandler(
    ILeagueDbQueryContext _db)
    : IQueryHandler<GetDivisionByIdQuery, GetDivisionByIdResponse>
{
    public async Task<ErrorOr<GetDivisionByIdResponse>> HandleAsync(
        GetDivisionByIdQuery query, CancellationToken cancellationToken = default)
    {
        var division = await _db.Divisions
            .FirstOrDefaultAsync(d => d.Id == query.DivisionId, cancellationToken);

        if (division is null)
            return Error.NotFound("League.DivisionNotFound",
                $"Division {query.DivisionId} was not found.");

        return new GetDivisionByIdResponse
        {
            Division = new DivisionDetail
            {
                DivisionId   = division.Id.ToString(),
                ConferenceId = division.ConferenceId.ToString(),
                StructureId  = division.StructureId.ToString(),
                LeagueId     = division.LeagueId.ToString(),
                Name         = division.Name
            }
        };
    }
}
