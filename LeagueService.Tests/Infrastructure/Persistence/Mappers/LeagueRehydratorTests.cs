using LeagueService.Domain.Enums;
using LeagueService.Infrastructure.Persistence.Mappers;
using LeagueService.Infrastructure.Persistence.PersistenceModels;

namespace LeagueServiceTests.Infrastructure.Persistence.Mappers;

[TestFixture]
public class LeagueRehydratorTests
{
    private LeagueRehydrator _rehydrator = null!;

    [SetUp]
    public void SetUp() => _rehydrator = new LeagueRehydrator();

    private static LeaguePersistenceModel BuildModel(
        string name = "Major League Baseball",
        string abbreviation = "MLB",
        List<LeagueStructurePersistenceModel>? structures = null,
        List<LeagueExternalIdPersistenceModel>? externalIds = null)
    {
        return new LeaguePersistenceModel
        {
            Id           = Guid.NewGuid(),
            Name         = name,
            Abbreviation = abbreviation,
            Structures   = structures ?? [],
            ExternalIds  = externalIds ?? [],
        };
    }

    [Test]
    public void Rehydrate_SetsScalarProperties()
    {
        var model = BuildModel("Major League Baseball", "MLB");

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var league = result.Value;
        Assert.That(league.Id.Value, Is.EqualTo(model.Id));
        Assert.That(league.Name, Is.EqualTo("Major League Baseball"));
        Assert.That(league.Abbreviation, Is.EqualTo("MLB"));
    }

    [Test]
    public void Rehydrate_WithStructureConferenceDivision_RestoresFullHierarchy()
    {
        var leagueId     = Guid.NewGuid();
        var structureId  = Guid.NewGuid();
        var conferenceId = Guid.NewGuid();
        var divisionId   = Guid.NewGuid();

        var model = new LeaguePersistenceModel
        {
            Id           = leagueId,
            Name         = "MLB",
            Abbreviation = "MLB",
            Structures =
            [
                new LeagueStructurePersistenceModel
                {
                    Id            = structureId,
                    LeagueId      = leagueId,
                    EffectiveFrom = new DateOnly(1969, 1, 1),
                    EffectiveTo   = null,
                    Conferences =
                    [
                        new ConferencePersistenceModel
                        {
                            Id          = conferenceId,
                            StructureId = structureId,
                            LeagueId    = leagueId,
                            Name        = "American League",
                            Divisions =
                            [
                                new DivisionPersistenceModel
                                {
                                    Id           = divisionId,
                                    ConferenceId = conferenceId,
                                    StructureId  = structureId,
                                    LeagueId     = leagueId,
                                    Name         = "AL East",
                                },
                            ],
                        },
                    ],
                },
            ],
            ExternalIds = [],
        };

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var league = result.Value;

        Assert.That(league.Structures, Has.Count.EqualTo(1));
        var structure = league.Structures[0];
        Assert.That(structure.Id.Value, Is.EqualTo(structureId));
        Assert.That(structure.EffectiveFrom, Is.EqualTo(new DateOnly(1969, 1, 1)));
        Assert.That(structure.EffectiveTo, Is.Null);
        Assert.That(structure.IsActive, Is.True);

        Assert.That(structure.Conferences, Has.Count.EqualTo(1));
        var conference = structure.Conferences[0];
        Assert.That(conference.Id.Value, Is.EqualTo(conferenceId));
        Assert.That(conference.Name, Is.EqualTo("American League"));

        Assert.That(conference.Divisions, Has.Count.EqualTo(1));
        var division = conference.Divisions[0];
        Assert.That(division.Id.Value, Is.EqualTo(divisionId));
        Assert.That(division.Name, Is.EqualTo("AL East"));
        Assert.That(division.ConferenceId.Value, Is.EqualTo(conferenceId));
    }

    [Test]
    public void Rehydrate_WithExternalId_RestoresExternalIds()
    {
        var model = BuildModel(externalIds:
        [
            new LeagueExternalIdPersistenceModel
            {
                LeagueId = Guid.NewGuid(),
                Source   = (int)LeagueExternalIdSource.MlbStatsApi,
                Value    = "1",
            },
        ]);

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var league = result.Value;
        Assert.That(league.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(league.ExternalIds[0].Source, Is.EqualTo(LeagueExternalIdSource.MlbStatsApi));
        Assert.That(league.ExternalIds[0].Value, Is.EqualTo("1"));
    }

    [Test]
    public void Rehydrate_WithDeactivatedStructure_RestoresEffectiveTo()
    {
        var model = BuildModel(structures:
        [
            new LeagueStructurePersistenceModel
            {
                Id            = Guid.NewGuid(),
                LeagueId      = Guid.NewGuid(),
                EffectiveFrom = new DateOnly(1969, 1, 1),
                EffectiveTo   = new DateOnly(1994, 1, 1),
                Conferences   = [],
            },
        ]);

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var structure = result.Value.Structures[0];
        Assert.That(structure.EffectiveTo, Is.EqualTo(new DateOnly(1994, 1, 1)));
        Assert.That(structure.IsActive, Is.False);
    }

    [Test]
    public void RoundTrip_MapThenRehydrate_PreservesAllData()
    {
        // Build domain aggregate
        var league = LeagueService.Domain.League.League.Register("Major League Baseball", "MLB").Value;
        var structureId = league.AddLeagueStructure(new DateOnly(1969, 1, 1)).Value;
        var alId = league.AddConference(structureId, "American League").Value;
        var nlId = league.AddConference(structureId, "National League").Value;
        league.AddDivision(structureId, alId, "AL East");
        league.AddDivision(structureId, alId, "AL West");
        league.AddDivision(structureId, nlId, "NL East");
        league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "1");

        // Map to persistence
        var mapper = new LeagueMapper();
        var model = new LeaguePersistenceModel { Id = league.Id.Value };
        mapper.Map(league, model);

        // Rehydrate back
        var result = _rehydrator.Rehydrate(model);
        Assert.That(result.IsError, Is.False);
        var rehydrated = result.Value;

        // Verify round-trip
        Assert.That(rehydrated.Id, Is.EqualTo(league.Id));
        Assert.That(rehydrated.Name, Is.EqualTo(league.Name));
        Assert.That(rehydrated.Abbreviation, Is.EqualTo(league.Abbreviation));
        Assert.That(rehydrated.Structures, Has.Count.EqualTo(1));

        var structure = rehydrated.Structures[0];
        Assert.That(structure.Conferences, Has.Count.EqualTo(2));

        var al = structure.Conferences.First(c => c.Name == "American League");
        Assert.That(al.Divisions, Has.Count.EqualTo(2));

        var nl = structure.Conferences.First(c => c.Name == "National League");
        Assert.That(nl.Divisions, Has.Count.EqualTo(1));

        Assert.That(rehydrated.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(rehydrated.ExternalIds[0].Source, Is.EqualTo(LeagueExternalIdSource.MlbStatsApi));
    }
}
