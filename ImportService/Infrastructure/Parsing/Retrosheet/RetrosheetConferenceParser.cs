using CsvHelper;
using CsvHelper.Configuration;
using ImportService.Application.Abstractions.Parsing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Parsing.Retrosheet;

public class RetrosheetConferenceParser : ICsvParser<ConferenceRowDto>
{
    public EntityType EntityType => EntityType.Conference;
    public ImportSource Source => ImportSource.Retrosheet;

    public IEnumerable<ConferenceRowDto> Parse(Stream csv)
    {
        var config = RetrosheetLeagueParser.CreateConfig();
        using var streamReader = new StreamReader(csv, leaveOpen: true);
        using var reader = new CsvReader(streamReader, config);
        reader.Context.RegisterClassMap<ConferenceRowDtoMap>();
        return reader.GetRecords<ConferenceRowDto>().ToList();
    }

    private sealed class ConferenceRowDtoMap : ClassMap<ConferenceRowDto>
    {
        public ConferenceRowDtoMap()
        {
            Parameter(nameof(ConferenceRowDto.ExternalId)).Name("external_id");
            Parameter(nameof(ConferenceRowDto.Name)).Name("name");
            Parameter(nameof(ConferenceRowDto.LeagueExternalId)).Name("league_external_id");
            Parameter(nameof(ConferenceRowDto.EffectiveFrom)).Name("effective_from");
        }
    }
}
