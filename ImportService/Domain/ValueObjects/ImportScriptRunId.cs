namespace ImportService.Domain.ValueObjects;

public record struct ImportScriptRunId(Guid Value)
{
    public static ImportScriptRunId New() => new(Guid.NewGuid());
    public static ImportScriptRunId From(Guid guid) => new(guid);
}
