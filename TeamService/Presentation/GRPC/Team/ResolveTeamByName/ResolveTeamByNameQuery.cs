using Baseball.Contracts.Team.V1;
using TeamService.Application.Abstractions.Messaging;

namespace TeamService.Presentation.GRPC.Team.ResolveTeamByName;

public record ResolveTeamByNameQuery(
    string Name,
    DateOnly? AsOfDate,
    int Limit) : IQuery<ResolveTeamByNameResponse>;
