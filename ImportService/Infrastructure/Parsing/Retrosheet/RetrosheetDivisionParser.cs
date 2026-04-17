using CsvHelper;
using CsvHelper.Configuration;
using ImportService.Application.Abstractions.Parsing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Parsing.Retrosheet;

public class RetrosheetDivisionParser : ICsvParser<DivisionRowDto>
{
    public EntityType EntityType => EntityType.Division;
    public ImportSource Source => ImportSource.Retrosheet;

    public IEnumerable<DivisionRowDto> Parse(Stream csv)
    {
        var config = RetrosheetLeagueParser.CreateConfig();
        using var streamReader = new StreamReader(csv, leaveOpen: true);
        using var reader = new CsvReader(streamReader, config);
        reader.Context.RegisterClassMap<DivisionRowDtoMap>();
        return reader.GetRecords<DivisionRowDto>().ToList();
    }

    private sealed class DivisionRowDtoMap : ClassMap<DivisionRowDto>
    {
        public DivisionRowDtoMap()
        {
            Parameter(nameof(DivisionRowDto.ExternalId)).Name("external_id");
            Parameter(nameof(DivisionRowDto.Name)).Name("name");
            Parameter(nameof(DivisionRowDto.ConferenceExternalId)).Name("conference_external_id");
            Parameter(nameof(DivisionRowDto.EffectiveFrom)).Name("effective_from");
        }
    }
}
