using Baseball.Contracts.League.V1;
using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Infrastructure.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LeagueService.Presentation.GRPC.League.GetAllLeagues;

public class GetAllLeaguesQueryHandler(
    ILeagueDbQueryContext _db)
    : IQueryHandler<GetAllLeaguesQuery, GetAllLeaguesResponse>
{
    public async Task<ErrorOr<GetAllLeaguesResponse>> HandleAsync(
        GetAllLeaguesQuery query, CancellationToken cancellationToken = default)
    {
        var leagues = await _db.Leagues
            .Select(l => new LeagueSummary
            {
                LeagueId    = l.Id.ToString(),
                Name        = l.Name,
                Abbreviation = l.Abbreviation
            })
            .ToListAsync(cancellationToken);

        var response = new GetAllLeaguesResponse();
        response.Leagues.AddRange(leagues);
        return response;
    }
}
