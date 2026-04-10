using System.Globalization;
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
        using var reader = new CsvReader(new StreamReader(csv, leaveOpen: true), config);
        reader.Read();
        reader.ReadHeader();

        var results = new List<DivisionRowDto>();
        while (reader.Read())
        {
            results.Add(new DivisionRowDto(
                reader.GetField("external_id") ?? "",
                reader.GetField("name") ?? "",
                reader.GetField("conference_external_id") ?? "",
                reader.GetField<DateOnly>("effective_from")));
        }
        return results;
    }
}
