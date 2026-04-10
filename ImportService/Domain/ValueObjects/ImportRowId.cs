namespace ImportService.Domain.ValueObjects;

public record struct ImportRowId(Guid Value)
{
    public static ImportRowId New() => new(Guid.NewGuid());
    public static ImportRowId From(Guid guid) => new(guid);
}
