using Baseball.Contracts.Stadium.V1;
using StadiumService.Application.Abstractions.Messaging;

namespace StadiumService.Presentation.GRPC.Stadium.GetStadiumsByIds;

public record GetStadiumsByIdsQuery(IReadOnlyList<Guid> StadiumIds) : IQuery<GetStadiumsByIdsResponse>;
