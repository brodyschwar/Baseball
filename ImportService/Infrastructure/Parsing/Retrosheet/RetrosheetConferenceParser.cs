using System.Globalization;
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
        using var reader = new CsvReader(new StreamReader(csv, leaveOpen: true), config);
        reader.Read();
        reader.ReadHeader();

        var results = new List<ConferenceRowDto>();
        while (reader.Read())
        {
            results.Add(new ConferenceRowDto(
                reader.GetField("external_id") ?? "",
                reader.GetField("name") ?? "",
                reader.GetField("league_external_id") ?? "",
                reader.GetField<DateOnly>("effective_from")));
        }
        return results;
    }
}
