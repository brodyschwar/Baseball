using Baseball.Contracts.Season.V1;
using SeasonService.Application.Abstractions.Messaging;

namespace SeasonService.Presentation.GRPC.Season.ListSeasonsByLeague;

public record ListSeasonsByLeagueQuery(Guid LeagueId) : IQuery<ListSeasonsByLeagueResponse>;
