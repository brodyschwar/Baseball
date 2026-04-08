using Baseball.Contracts.Team.V1;
using TeamService.Application.Abstractions.Messaging;
using DomainSource = TeamService.Domain.Enums.TeamExternalIdSource;

namespace TeamService.Presentation.GRPC.Team.GetTeamByExternalId;

public record GetTeamByExternalIdQuery(DomainSource Source, string Value)
    : IQuery<GetTeamByExternalIdResponse>;
