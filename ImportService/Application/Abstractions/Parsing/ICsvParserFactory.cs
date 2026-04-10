using ImportService.Domain.Enums;

namespace ImportService.Application.Abstractions.Parsing;

public interface ICsvParserFactory
{
    /// <summary>
    /// Resolves the CSV parser for the given entity type and source.
    /// Returns <c>false</c> when no parser is registered for the combination.
    /// </summary>
    bool TryGetParser(EntityType entityType, ImportSource source, out ICsvParser<object> parser);
}
