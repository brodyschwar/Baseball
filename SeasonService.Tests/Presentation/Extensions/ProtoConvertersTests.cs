using Baseball.Contracts.Season.V1;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using SeasonService.Presentation.Extensions;
using ProtoGameType   = Baseball.Contracts.Season.V1.GameType;
using ProtoGameStatus = Baseball.Contracts.Season.V1.GameStatus;

namespace SeasonServiceTests.Presentation.Extensions;

[TestFixture]
public class ProtoConvertersTests
{
    private static ScheduledGamePersistenceModel ValidModel() => new()
    {
        Id          = Guid.NewGuid(),
        LeagueId    = Guid.NewGuid(),
        Year        = 2024,
        HomeTeamId  = Guid.NewGuid(),
        AwayTeamId  = Guid.NewGuid(),
        StadiumId   = Guid.NewGuid(),
        ScheduledAt = DateTimeOffset.UtcNow,
        GameType    = 1,   // SpringTraining in DomainGameType enum
        Status      = 1    // Scheduled in DomainGameStatus enum
    };

    [Test]
    public void TestToProto_WhenModelIsValid_ReturnsProto()
    {
        var model = ValidModel();

        var result = model.ToProto();

        Assert.That(result, Is.Not.Null);
        Assert.That(result.ScheduledGameId, Is.EqualTo(model.Id.ToString()));
        Assert.That(result.LeagueId, Is.EqualTo(model.LeagueId.ToString()));
        Assert.That(result.Year, Is.EqualTo(model.Year));
        Assert.That(result.HomeTeamId, Is.EqualTo(model.HomeTeamId.ToString()));
        Assert.That(result.AwayTeamId, Is.EqualTo(model.AwayTeamId.ToString()));
        Assert.That(result.StadiumId, Is.EqualTo(model.StadiumId.ToString()));
        Assert.That(result.ScheduledGameId, Is.Not.Empty);
        Assert.That(result.LeagueId, Is.Not.Empty);
    }

    [Test]
    public void TestToProto_WhenGameTypeIsOutOfRange_ThrowsInvalidOperationException()
    {
        var model = ValidModel();
        model.GameType = 999;

        Assert.Throws<InvalidOperationException>(() => model.ToProto());
    }

    [Test]
    public void TestToProto_WhenStatusIsOutOfRange_ThrowsInvalidOperationException()
    {
        var model = ValidModel();
        model.Status = 999;

        Assert.Throws<InvalidOperationException>(() => model.ToProto());
    }

    [Test]
    public void TestToProto_WhenGameTypeIsNegative_ThrowsInvalidOperationException()
    {
        var model = ValidModel();
        model.GameType = -1;

        Assert.Throws<InvalidOperationException>(() => model.ToProto());
    }

    [Test]
    public void TestToProto_WhenStatusIsNegative_ThrowsInvalidOperationException()
    {
        var model = ValidModel();
        model.Status = -1;

        Assert.Throws<InvalidOperationException>(() => model.ToProto());
    }

    // DomainGameType int values:
    //   SpringTraining = 1, RegularSeason = 2, WildCard = 3,
    //   DivisionSeries = 4, ChampionshipSeries = 5, WorldSeries = 6, AllStar = 7
    [TestCase(1, ProtoGameType.SpringTraining)]
    [TestCase(2, ProtoGameType.RegularSeason)]
    [TestCase(3, ProtoGameType.WildCard)]
    [TestCase(4, ProtoGameType.DivisionSeries)]
    [TestCase(5, ProtoGameType.ChampionshipSeries)]
    [TestCase(6, ProtoGameType.WorldSeries)]
    [TestCase(7, ProtoGameType.AllStar)]
    public void TestToProto_WhenGameTypeIsValid_MapsToCorrectProtoGameType(
        int dbValue, ProtoGameType expectedProtoGameType)
    {
        var model = ValidModel();
        model.GameType = dbValue;

        var result = model.ToProto();

        Assert.That(result.GameType, Is.EqualTo(expectedProtoGameType));
    }
}
