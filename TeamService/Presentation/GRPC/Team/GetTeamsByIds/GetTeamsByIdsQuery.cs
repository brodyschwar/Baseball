using Baseball.Contracts.Team.V1;
using TeamService.Application.Abstractions.Messaging;

namespace TeamService.Presentation.GRPC.Team.GetTeamsByIds;

public record GetTeamsByIdsQuery(IReadOnlyList<Guid> TeamIds) : IQuery<GetTeamsByIdsResponse>;
