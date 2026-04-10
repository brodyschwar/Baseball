using ImportService.Application.Abstractions.Parsing;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Parsing;

public class CsvParserFactory(IEnumerable<ICsvParser<object>> parsers) : ICsvParserFactory
{
    private readonly IReadOnlyDictionary<(EntityType, ImportSource), ICsvParser<object>> _registry =
        parsers.ToDictionary(p => (p.EntityType, p.Source));

    public bool TryGetParser(EntityType entityType, ImportSource source, out ICsvParser<object> parser) =>
        _registry.TryGetValue((entityType, source), out parser!);
}
