using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Commands.Stadium.AssignStadiumExternalId;

public record AssignStadiumExternalIdCommand(
    StadiumId StadiumId,
    StadiumExternalId ExternalId) : ICommand;
