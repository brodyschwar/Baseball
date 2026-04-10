namespace ImportService.Domain;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
