namespace ImportService.Domain.ValueObjects;

public record struct ImportJobId(Guid Value)
{
    public static ImportJobId New() => new(Guid.NewGuid());
    public static ImportJobId From(Guid guid) => new(guid);
}
