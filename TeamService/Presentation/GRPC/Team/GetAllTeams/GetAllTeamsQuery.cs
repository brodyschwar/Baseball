using Baseball.Contracts.Team.V1;
using TeamService.Application.Abstractions.Messaging;

namespace TeamService.Presentation.GRPC.Team.GetAllTeams;

public record GetAllTeamsQuery(DateOnly? AsOfDate) : IQuery<GetAllTeamsResponse>;
