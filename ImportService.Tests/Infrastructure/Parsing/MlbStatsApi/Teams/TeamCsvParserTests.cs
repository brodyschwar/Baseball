using System.Text;
using ImportService.Infrastructure.Parsing.MlbStatsApi.Teams;
using ImportService.Application.RowDtos;

namespace ImportService.Tests.Infrastructure.Parsing.MlbStatsApi.Teams;

[TestFixture]
public class TeamCsvParserTests
{
    private TeamCsvParser _sut;

    [SetUp]
    public void SetUp()
    {
        _sut = new TeamCsvParser();
    }

    [Test]
    public void Parse_WithValidCsv_ReturnsExpectedDtos()
    {
        var csv = new StringBuilder();
        csv.AppendLine("external_id,city,nickname,abbreviation,effective_from_year,effective_from_month,effective_from_day,mlb_stats_api_id,retrosheet_id");
        csv.AppendLine("108,Los Angeles,Angels,LAA,1961,1,1,108,ANA");

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv.ToString()));
        var results = _sut.Parse(stream).ToList();

        Assert.That(results, Has.Count.EqualTo(1));
        var dto = results[0];
        Assert.That(dto.ExternalId, Is.EqualTo("108"));
        Assert.That(dto.City, Is.EqualTo("Los Angeles"));
        Assert.That(dto.Nickname, Is.EqualTo("Angels"));
        Assert.That(dto.Abbreviation, Is.EqualTo("LAA"));
        Assert.That(dto.EffectiveFromYear, Is.EqualTo(1961));
        Assert.That(dto.EffectiveFromMonth, Is.EqualTo(1));
        Assert.That(dto.EffectiveFromDay, Is.EqualTo(1));
        Assert.That(dto.MlbStatsApiId, Is.EqualTo("108"));
        Assert.That(dto.RetrosheetId, Is.EqualTo("ANA"));
    }

    [Test]
    public void Parse_WithPrepareHeaderConflict_ReproducesError()
    {
        // This test simulates what I think was happening
        var csv = new StringBuilder();
        csv.AppendLine("external_id,city,nickname,abbreviation,effective_from_year,effective_from_month,effective_from_day,mlb_stats_api_id,retrosheet_id");
        csv.AppendLine("108,Los Angeles,Angels,LAA,1961,1,1,108,ANA");

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv.ToString()));
        
        // If it throws, we reproduced it (or a variant of it)
        Assert.DoesNotThrow(() => _sut.Parse(stream).ToList());
    }
}
