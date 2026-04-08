namespace StadiumService.Domain;

/// <summary>
/// Marker interface for all domain events raised by aggregate roots.
/// Events are collected by the aggregate and pulled by the repository at save time.
/// </summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
