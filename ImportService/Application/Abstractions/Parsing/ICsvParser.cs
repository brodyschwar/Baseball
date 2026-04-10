using ImportService.Domain.Enums;

namespace ImportService.Application.Abstractions.Parsing;

public interface ICsvParser<out TRowDto>
{
    EntityType EntityType { get; }
    ImportSource Source { get; }
    IEnumerable<TRowDto> Parse(Stream csv);
}
