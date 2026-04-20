using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using ImportService.Application.Abstractions.Parsing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Parsing.MlbStatsApi.Teams;

public sealed class TeamCsvParser : ICsvParser<TeamRowDto>
{
    public EntityType EntityType => EntityType.Team;
    public ImportSource Source => ImportSource.MlbStatsApi;

    public IEnumerable<TeamRowDto> Parse(Stream csv)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim,
            MissingFieldFound = null,
            HeaderValidated = null,
            PrepareHeaderForMatch = args => args.Header.ToLowerInvariant().Replace("_", ""),
        };

        using var reader = new StreamReader(csv, leaveOpen: true);
        using var csvReader = new CsvReader(reader, config);
        csvReader.Context.RegisterClassMap<TeamRowMap>();
        return csvReader.GetRecords<TeamRowDto>().ToList();
    }

    private sealed class TeamRowMap : ClassMap<TeamRowDto>
    {
        public TeamRowMap()
        {
            Map(m => m.ExternalId).Name("external_id");
            Map(m => m.City).Name("city").Optional();
            Map(m => m.Nickname).Name("nickname");
            Map(m => m.Abbreviation).Name("abbreviation");
            Map(m => m.EffectiveFromYear).Name("effective_from_year");
            Map(m => m.EffectiveFromMonth).Name("effective_from_month");
            Map(m => m.EffectiveFromDay).Name("effective_from_day");
            Map(m => m.MlbStatsApiId).Name("mlb_stats_api_id").Optional();
            Map(m => m.RetrosheetId).Name("retrosheet_id").Optional();
        }
    }
}
