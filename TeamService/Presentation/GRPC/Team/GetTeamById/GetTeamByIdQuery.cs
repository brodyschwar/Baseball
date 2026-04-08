using Baseball.Contracts.Team.V1;
using TeamService.Application.Abstractions.Messaging;

namespace TeamService.Presentation.GRPC.Team.GetTeamById;

public record GetTeamByIdQuery(Guid TeamId) : IQuery<GetTeamByIdResponse>;
