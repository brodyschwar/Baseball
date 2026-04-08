using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Events;

public record PlayerRegistered(
    PlayerId PlayerId,
    FullName Name,
    DateOnly DateOfBirth,
    DateTimeOffset OccurredAt) : IDomainEvent;
