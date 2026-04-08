using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Events;

[OutboxEventType("stadium.external-id-assigned")]
public record StadiumExternalIdAssigned(
    StadiumId StadiumId,
    StadiumExternalIdSource Source,
    string Value,
    DateTimeOffset OccurredAt) : IDomainEvent;
