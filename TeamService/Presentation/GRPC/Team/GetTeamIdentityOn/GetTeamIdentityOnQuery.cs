using Baseball.Contracts.Team.V1;
using TeamService.Application.Abstractions.Messaging;

namespace TeamService.Presentation.GRPC.Team.GetTeamIdentityOn;

public record GetTeamIdentityOnQuery(Guid TeamId, DateOnly Date)
    : IQuery<GetTeamIdentityOnResponse>;
