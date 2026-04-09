using LeagueService.Domain.Enums;
using LeagueService.Domain.League;
using LeagueService.Domain.ValueObjects;
using LeagueService.Infrastructure.Persistence.Mappers;
using LeagueService.Infrastructure.Persistence.PersistenceModels;

namespace LeagueServiceTests.Infrastructure.Persistence.Mappers;

[TestFixture]
public class LeagueMapperTests
{
    private LeagueMapper _mapper = null!;

    [SetUp]
    public void SetUp() => _mapper = new LeagueMapper();

    [Test]
    public void Map_SetsScalarProperties()
    {
        var league = League.Register("Major League Baseball", "MLB").Value;
        var model = new LeaguePersistenceModel { Id = league.Id.Value };

        _mapper.Map(league, model);

        Assert.That(model.Id, Is.EqualTo(league.Id.Value));
        Assert.That(model.Name, Is.EqualTo("Major League Baseball"));
        Assert.That(model.Abbreviation, Is.EqualTo("MLB"));
    }

    [Test]
    public void Map_WithStructureAndConferencesAndDivisions_PopulatesCollections()
    {
        var league = League.Register("MLB", "MLB").Value;
        var structureId = league.AddLeagueStructure(new DateOnly(1969, 1, 1)).Value;
        var confId = league.AddConference(structureId, "American League").Value;
        league.AddDivision(structureId, confId, "AL East");

        var model = new LeaguePersistenceModel { Id = league.Id.Value };
        _mapper.Map(league, model);

        Assert.That(model.Structures, Has.Count.EqualTo(1));
        var structureModel = model.Structures[0];
        Assert.That(structureModel.Id, Is.EqualTo(structureId.Value));
        Assert.That(structureModel.LeagueId, Is.EqualTo(league.Id.Value));
        Assert.That(structureModel.EffectiveFrom, Is.EqualTo(new DateOnly(1969, 1, 1)));
        Assert.That(structureModel.EffectiveTo, Is.Null);

        Assert.That(structureModel.Conferences, Has.Count.EqualTo(1));
        var confModel = structureModel.Conferences[0];
        Assert.That(confModel.Id, Is.EqualTo(confId.Value));
        Assert.That(confModel.StructureId, Is.EqualTo(structureId.Value));
        Assert.That(confModel.LeagueId, Is.EqualTo(league.Id.Value));
        Assert.That(confModel.Name, Is.EqualTo("American League"));

        Assert.That(confModel.Divisions, Has.Count.EqualTo(1));
        var divModel = confModel.Divisions[0];
        Assert.That(divModel.Name, Is.EqualTo("AL East"));
        Assert.That(divModel.ConferenceId, Is.EqualTo(confId.Value));
        Assert.That(divModel.StructureId, Is.EqualTo(structureId.Value));
        Assert.That(divModel.LeagueId, Is.EqualTo(league.Id.Value));
    }

    [Test]
    public void Map_WithExternalId_PopulatesExternalIds()
    {
        var league = League.Register("MLB", "MLB").Value;
        league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "1");

        var model = new LeaguePersistenceModel { Id = league.Id.Value };
        _mapper.Map(league, model);

        Assert.That(model.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(model.ExternalIds[0].Source, Is.EqualTo((int)LeagueExternalIdSource.MlbStatsApi));
        Assert.That(model.ExternalIds[0].Value, Is.EqualTo("1"));
        Assert.That(model.ExternalIds[0].LeagueId, Is.EqualTo(league.Id.Value));
    }

    [Test]
    public void Map_WhenConferenceRemoved_ReconcilesDeletion()
    {
        // Arrange: start with a conference in the model
        var league = League.Register("MLB", "MLB").Value;
        var structureId = league.AddLeagueStructure(new DateOnly(1969, 1, 1)).Value;
        var confId = league.AddConference(structureId, "American League").Value;

        var model = new LeaguePersistenceModel { Id = league.Id.Value };
        _mapper.Map(league, model); // populate model

        // Now rebuild domain with no conferences (simulate deactivation/removal scenario
        // by rehydrating without the conference)
        var emptyLeague = League.Rehydrate(
            league.Id,
            league.Name,
            league.Abbreviation,
            [new LeagueStructure(structureId, new DateOnly(1969, 1, 1), null, [])],
            []);

        _mapper.Map(emptyLeague, model);

        Assert.That(model.Structures[0].Conferences, Is.Empty);
    }

    [Test]
    public void Map_WithDeactivatedStructure_SetsEffectiveTo()
    {
        var league = League.Register("MLB", "MLB").Value;
        var structureId = league.AddLeagueStructure(new DateOnly(1969, 1, 1)).Value;
        league.DeactivateLeagueStructure(structureId, new DateOnly(1994, 1, 1));

        var model = new LeaguePersistenceModel { Id = league.Id.Value };
        _mapper.Map(league, model);

        Assert.That(model.Structures[0].EffectiveTo, Is.EqualTo(new DateOnly(1994, 1, 1)));
    }
}
