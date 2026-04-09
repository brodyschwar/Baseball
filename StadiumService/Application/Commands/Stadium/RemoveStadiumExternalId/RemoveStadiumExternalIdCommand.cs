using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Commands.Stadium.RemoveStadiumExternalId;

public record RemoveStadiumExternalIdCommand(
    StadiumId StadiumId,
    StadiumExternalIdSource Source) : ICommand;
