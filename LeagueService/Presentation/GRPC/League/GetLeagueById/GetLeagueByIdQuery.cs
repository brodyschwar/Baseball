using Baseball.Contracts.League.V1;
using LeagueService.Application.Abstractions.Messaging;

namespace LeagueService.Presentation.GRPC.League.GetLeagueById;

public record GetLeagueByIdQuery(Guid LeagueId) : IQuery<GetLeagueByIdResponse>;
