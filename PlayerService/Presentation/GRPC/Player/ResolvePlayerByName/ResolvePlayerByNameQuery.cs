using Baseball.Contracts.Player.V1;
using PlayerService.Application.Abstractions.Messaging;

namespace PlayerService.Presentation.GRPC.Player.ResolvePlayerByName;

public record ResolvePlayerByNameQuery(
    string Name,
    DateOnly? DateOfBirthHint,
    int Limit) : IQuery<ResolvePlayerByNameResponse>;
