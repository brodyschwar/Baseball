using Baseball.Contracts.Player.V1;
using PlayerService.Application.Abstractions.Messaging;

namespace PlayerService.Presentation.GRPC.Player.GetPlayerById;

public record GetPlayerByIdQuery(Guid PlayerId) : IQuery<GetPlayerByIdResponse>;
