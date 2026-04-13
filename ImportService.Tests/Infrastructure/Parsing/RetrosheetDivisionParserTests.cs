using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using ImportService.Infrastructure.Parsing.Retrosheet;

namespace ImportService.Tests.Infrastructure.Parsing;

[TestFixture]
public class RetrosheetDivisionParserTests
{
    private RetrosheetDivisionParser _sut;

    [SetUp]
    public void SetUp() => _sut = new RetrosheetDivisionParser();

    [Test]
    public void EntityType_IsDivision() => Assert.That(_sut.EntityType, Is.EqualTo(EntityType.Division));

    [Test]
    public void Source_IsRetrosheet() => Assert.That(_sut.Source, Is.EqualTo(ImportSource.Retrosheet));

    [Test]
    public void Parse_WhenValidCsv_ReturnsDtos()
    {
        const string csv = """
            external_id,name,conference_external_id,effective_from
            AL-WEST,American League West,AL-WEST-CONF,1969-01-01
            NL-EAST,National League East,NL-EAST-CONF,1969-01-01
            """;

        var result = _sut.Parse(ToCsvStream(csv)).ToList();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].ExternalId, Is.EqualTo("AL-WEST"));
            Assert.That(result[0].Name, Is.EqualTo("American League West"));
            Assert.That(result[0].ConferenceExternalId, Is.EqualTo("AL-WEST-CONF"));
            Assert.That(result[0].EffectiveFrom, Is.EqualTo(new DateOnly(1969, 1, 1)));
        });
    }

    [Test]
    public void Parse_WhenEffectiveFromIsInvalidDate_ThrowsCsvHelperException()
    {
        const string csv = """
            external_id,name,conference_external_id,effective_from
            AL-WEST,American League West,AL-WEST-CONF,not-a-date
            """;

        Assert.That(
            () => _sut.Parse(ToCsvStream(csv)).ToList(),
            Throws.InstanceOf<CsvHelper.CsvHelperException>());
    }

    private static Stream ToCsvStream(string content) =>
        new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
}
