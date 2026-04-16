using Baseball.Contracts.Team.V1;
using TeamService.Application.Abstractions.Messaging;

namespace TeamService.Presentation.GRPC.Team.GetTeamSummariesByIds;

public record GetTeamSummariesByIdsQuery(IReadOnlyList<Guid> TeamIds) : IQuery<GetTeamSummariesByIdsResponse>;
