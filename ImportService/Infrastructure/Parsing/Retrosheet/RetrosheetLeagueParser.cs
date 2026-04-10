using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using ImportService.Application.Abstractions.Parsing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Parsing.Retrosheet;

public class RetrosheetLeagueParser : ICsvParser<LeagueRowDto>
{
    public EntityType EntityType => EntityType.League;
    public ImportSource Source => ImportSource.Retrosheet;

    public IEnumerable<LeagueRowDto> Parse(Stream csv)
    {
        var config = CreateConfig();
        using var reader = new CsvReader(new StreamReader(csv, leaveOpen: true), config);
        reader.Read();
        reader.ReadHeader();

        var results = new List<LeagueRowDto>();
        while (reader.Read())
        {
            results.Add(new LeagueRowDto(
                reader.GetField("external_id") ?? "",
                reader.GetField("name") ?? "",
                reader.GetField("abbreviation") ?? ""));
        }
        return results;
    }

    internal static CsvConfiguration CreateConfig() => new(CultureInfo.InvariantCulture)
    {
        HasHeaderRecord = true,
        TrimOptions = TrimOptions.Trim,
        MissingFieldFound = null,
        HeaderValidated = null,
        // Normalises headers so external_id, ExternalId, EXTERNAL_ID all match the same field.
        PrepareHeaderForMatch = args => args.Header.ToLowerInvariant().Replace("_", ""),
    };
}
