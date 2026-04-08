using Baseball.Contracts.Player.V1;
using PlayerService.Application.Abstractions.Messaging;
using DomainSource = PlayerService.Domain.Enums.PlayerExternalIdSource;

namespace PlayerService.Presentation.GRPC.Player.GetPlayerByExternalId;

public record GetPlayerByExternalIdQuery(DomainSource Source, string Value)
    : IQuery<GetPlayerByExternalIdResponse>;
