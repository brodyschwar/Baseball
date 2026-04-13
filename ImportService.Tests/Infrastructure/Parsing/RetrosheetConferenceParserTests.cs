using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using ImportService.Infrastructure.Parsing.Retrosheet;

namespace ImportService.Tests.Infrastructure.Parsing;

[TestFixture]
public class RetrosheetConferenceParserTests
{
    private RetrosheetConferenceParser _sut;

    [SetUp]
    public void SetUp() => _sut = new RetrosheetConferenceParser();

    [Test]
    public void EntityType_IsConference() => Assert.That(_sut.EntityType, Is.EqualTo(EntityType.Conference));

    [Test]
    public void Source_IsRetrosheet() => Assert.That(_sut.Source, Is.EqualTo(ImportSource.Retrosheet));

    [Test]
    public void Parse_WhenValidCsv_ReturnsDtos()
    {
        const string csv = """
            external_id,name,league_external_id,effective_from
            NL-AM,American Division,NL,1876-04-22
            NL-NAT,National Division,NL,1876-04-22
            """;

        var result = _sut.Parse(ToCsvStream(csv)).ToList();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].ExternalId, Is.EqualTo("NL-AM"));
            Assert.That(result[0].Name, Is.EqualTo("American Division"));
            Assert.That(result[0].LeagueExternalId, Is.EqualTo("NL"));
            Assert.That(result[0].EffectiveFrom, Is.EqualTo(new DateOnly(1876, 4, 22)));
        });
    }

    [Test]
    public void Parse_WithExtraColumns_IgnoresExtra()
    {
        const string csv = """
            external_id,name,league_external_id,effective_from,unknown_column
            AL-EAST,American League East,AL,1969-01-01,ignored
            """;

        var result = _sut.Parse(ToCsvStream(csv)).ToList();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Name, Is.EqualTo("American League East"));
    }

    [Test]
    public void Parse_WhenEffectiveFromIsInvalidDate_ThrowsCsvHelperException()
    {
        const string csv = """
            external_id,name,league_external_id,effective_from
            AL-EAST,American League East,AL,not-a-date
            """;

        Assert.That(
            () => _sut.Parse(ToCsvStream(csv)).ToList(),
            Throws.InstanceOf<CsvHelper.CsvHelperException>());
    }

    private static Stream ToCsvStream(string content) =>
        new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
}
