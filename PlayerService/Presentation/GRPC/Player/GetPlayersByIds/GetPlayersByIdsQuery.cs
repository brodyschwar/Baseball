using Baseball.Contracts.Player.V1;
using PlayerService.Application.Abstractions.Messaging;

namespace PlayerService.Presentation.GRPC.Player.GetPlayersByIds;

public record GetPlayersByIdsQuery(IReadOnlyList<Guid> PlayerIds) : IQuery<GetPlayersByIdsResponse>;
