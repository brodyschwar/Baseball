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
        return csvReader.GetRecords<TeamRowDto>().ToList();
    }
}
