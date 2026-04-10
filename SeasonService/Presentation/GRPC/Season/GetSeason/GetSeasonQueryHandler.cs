using Baseball.Contracts.Season.V1;
using ProtoSeason = Baseball.Contracts.Season.V1.Season;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Presentation.Extensions;

namespace SeasonService.Presentation.GRPC.Season.GetSeason;

public class GetSeasonQueryHandler(ISeasonDbQueryContext _db)
    : IQueryHandler<GetSeasonQuery, GetSeasonResponse>
{
    public async Task<ErrorOr<GetSeasonResponse>> HandleAsync(
        GetSeasonQuery query, CancellationToken cancellationToken = default)
    {
        var season = await _db.Seasons
            .Include(s => s.TeamSeasons)
            .FirstOrDefaultAsync(
                s => s.LeagueId == query.LeagueId && s.Year == query.Year,
                cancellationToken);

        if (season is null)
            return Error.NotFound("Season.NotFound",
                $"Season ({query.LeagueId}, {query.Year}) not found.");

        var proto = new ProtoSeason
        {
            LeagueId = season.LeagueId.ToString(),
            Year     = season.Year
        };
        proto.TeamSeasons.AddRange(season.TeamSeasons.Select(ts => ts.ToProto()));

        return new GetSeasonResponse { Season = proto };
    }
}
