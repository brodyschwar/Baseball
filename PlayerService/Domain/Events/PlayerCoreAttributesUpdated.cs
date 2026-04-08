using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

[OutboxEventType("player.core-updated")]
public record PlayerCoreAttributesUpdated(
    PlayerId PlayerId,
    FullName Name,
    int? HeightInches,
    DateOnly? DebutDate,
    BirthCity BirthCity,
    DateTimeOffset OccurredAt) : IDomainEvent;
