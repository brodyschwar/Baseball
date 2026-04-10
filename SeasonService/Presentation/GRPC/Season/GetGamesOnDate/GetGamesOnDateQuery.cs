using Baseball.Contracts.Season.V1;
using SeasonService.Application.Abstractions.Messaging;

namespace SeasonService.Presentation.GRPC.Season.GetGamesOnDate;

public record GetGamesOnDateQuery(Guid LeagueId, int Year, DateOnly Date) : IQuery<GetGamesOnDateResponse>;
