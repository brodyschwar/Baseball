using Baseball.Contracts.League.V1;
using LeagueService.Application.Abstractions.Messaging;

namespace LeagueService.Presentation.GRPC.League.GetDivisionById;

public record GetDivisionByIdQuery(Guid DivisionId) : IQuery<GetDivisionByIdResponse>;
