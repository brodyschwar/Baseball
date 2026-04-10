using Baseball.Contracts.Season.V1;
using SeasonService.Application.Abstractions.Messaging;

namespace SeasonService.Presentation.GRPC.Season.GetTeamSeason;

public record GetTeamSeasonQuery(Guid TeamId, Guid LeagueId, int Year) : IQuery<GetTeamSeasonResponse>;
