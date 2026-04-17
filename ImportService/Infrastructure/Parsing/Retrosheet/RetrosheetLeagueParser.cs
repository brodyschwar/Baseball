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
        using var streamReader = new StreamReader(csv, leaveOpen: true);
        using var reader = new CsvReader(streamReader, config);
        reader.Context.RegisterClassMap<LeagueRowDtoMap>();
        return reader.GetRecords<LeagueRowDto>().ToList();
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

    private sealed class LeagueRowDtoMap : ClassMap<LeagueRowDto>
    {
        public LeagueRowDtoMap()
        {
            Parameter(nameof(LeagueRowDto.ExternalId)).Name("external_id");
            Parameter(nameof(LeagueRowDto.Name)).Name("name");
            Parameter(nameof(LeagueRowDto.Abbreviation)).Name("abbreviation");
        }
    }
}
