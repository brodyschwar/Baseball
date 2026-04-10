using Baseball.Contracts.Season.V1;
using SeasonService.Application.Abstractions.Messaging;

namespace SeasonService.Presentation.GRPC.Season.GetMostRecentSeason;

public record GetMostRecentSeasonQuery(Guid LeagueId) : IQuery<GetMostRecentSeasonResponse>;
