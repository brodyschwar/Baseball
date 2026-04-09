using Baseball.Contracts.League.V1;
using LeagueService.Application.Abstractions.Messaging;

namespace LeagueService.Presentation.GRPC.League.GetAllLeagues;

public record GetAllLeaguesQuery : IQuery<GetAllLeaguesResponse>;
