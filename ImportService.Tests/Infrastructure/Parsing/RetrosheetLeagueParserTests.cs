using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using ImportService.Infrastructure.Parsing.Retrosheet;

namespace ImportService.Tests.Infrastructure.Parsing;

[TestFixture]
public class RetrosheetLeagueParserTests
{
    private RetrosheetLeagueParser _sut;

    [SetUp]
    public void SetUp() => _sut = new RetrosheetLeagueParser();

    [Test]
    public void EntityType_IsLeague() => Assert.That(_sut.EntityType, Is.EqualTo(EntityType.League));

    [Test]
    public void Source_IsRetrosheet() => Assert.That(_sut.Source, Is.EqualTo(ImportSource.Retrosheet));

    [Test]
    public void Parse_WhenValidCsv_ReturnsDtos()
    {
        const string csv = """
            external_id,name,abbreviation
            NL,National League,NL
            AL,American League,AL
            """;

        var result = _sut.Parse(ToCsvStream(csv)).ToList();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(result[0], Is.EqualTo(new LeagueRowDto("NL", "National League", "NL")));
            Assert.That(result[1], Is.EqualTo(new LeagueRowDto("AL", "American League", "AL")));
        });
    }

    [Test]
    public void Parse_TrimsWhitespace_ReturnsTrimmedValues()
    {
        const string csv = """
            external_id,name,abbreviation
              FL , Federal League , FL
            """;

        var result = _sut.Parse(ToCsvStream(csv)).ToList();

        Assert.That(result[0].Name, Is.EqualTo("Federal League"));
        Assert.That(result[0].ExternalId, Is.EqualTo("FL"));
    }

    [Test]
    public void Parse_HeaderCaseInsensitive_ParsesCorrectly()
    {
        const string csv = """
            EXTERNAL_ID,NAME,ABBREVIATION
            NPB,Nippon Professional Baseball,NPB
            """;

        var result = _sut.Parse(ToCsvStream(csv)).ToList();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].ExternalId, Is.EqualTo("NPB"));
    }

    [Test]
    public void Parse_WhenRequiredColumnAbsent_ThrowsCsvHelperException()
    {
        // ClassMap Parameter mapping: missing constructor arg → CsvHelperException (stricter than old GetField approach)
        const string csv = """
            name,abbreviation
            National League,NL
            """;

        Assert.That(
            () => _sut.Parse(ToCsvStream(csv)).ToList(),
            Throws.InstanceOf<CsvHelper.CsvHelperException>());
    }

    private static Stream ToCsvStream(string content) =>
        new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
}
