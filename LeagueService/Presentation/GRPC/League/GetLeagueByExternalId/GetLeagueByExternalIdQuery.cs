using Baseball.Contracts.League.V1;
using LeagueService.Application.Abstractions.Messaging;
using DomainSource = LeagueService.Domain.Enums.LeagueExternalIdSource;

namespace LeagueService.Presentation.GRPC.League.GetLeagueByExternalId;

public record GetLeagueByExternalIdQuery(
    DomainSource Source,
    string Value) : IQuery<GetLeagueByExternalIdResponse>;
