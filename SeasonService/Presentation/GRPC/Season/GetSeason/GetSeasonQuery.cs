using Baseball.Contracts.Season.V1;
using SeasonService.Application.Abstractions.Messaging;

namespace SeasonService.Presentation.GRPC.Season.GetSeason;

public record GetSeasonQuery(Guid LeagueId, int Year) : IQuery<GetSeasonResponse>;
