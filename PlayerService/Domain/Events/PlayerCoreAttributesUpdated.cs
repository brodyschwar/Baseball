using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

public record PlayerCoreAttributesUpdated(
    PlayerId PlayerId,
    DateTimeOffset OccurredAt) : IDomainEvent;
