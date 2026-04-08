using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;
using TeamService.Infrastructure.Persistence.Mappers;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamServiceTests.Builders;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamServiceTests.Infrastructure.Persistence.Mappers;

[TestFixture]
public class TeamMapperTests
{
    private TeamMapper _sut;

    [SetUp]
    public void SetUp()
    {
        _sut = new TeamMapper();
    }

    [Test]
    public void Map_ShouldMapId()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var model = new TeamPersistenceModel();

        // Act
        _sut.Map(team, model);

        // Assert
        Assert.That(model.Id, Is.EqualTo(team.Id.Value));
    }

    [Test]
    public void Map_ShouldMapFoundingIdentityPeriod()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var model = new TeamPersistenceModel();

        // Act
        _sut.Map(team, model);

        // Assert
        Assert.That(model.IdentityPeriods, Has.Count.EqualTo(1));
        var period = model.IdentityPeriods[0];
        Assert.That(period.TeamId, Is.EqualTo(team.Id.Value));
        Assert.That(period.City, Is.EqualTo("Boston"));
        Assert.That(period.Nickname, Is.EqualTo("Red Sox"));
        Assert.That(period.Abbreviation, Is.EqualTo("BOS"));
        Assert.That(period.ChangeReason, Is.Null);
        Assert.That(period.EffectiveTo, Is.Null);
    }

    [Test]
    public void Map_ShouldMapMultipleIdentityPeriods()
    {
        // Arrange
        var team = TeamBuilder.ExposToNationals();
        var model = new TeamPersistenceModel();

        // Act
        _sut.Map(team, model);

        // Assert
        Assert.That(model.IdentityPeriods, Has.Count.EqualTo(2));
        Assert.That(model.IdentityPeriods.Any(p => p.Nickname == "Expos"), Is.True);
        Assert.That(model.IdentityPeriods.Any(p => p.Nickname == "Nationals"), Is.True);
        Assert.That(model.IdentityPeriods.Single(p => p.Nickname == "Nationals").ChangeReason,
            Is.EqualTo((int)IdentityChangeReason.Relocation));
    }

    [Test]
    public void Map_ShouldReconcileIdentityPeriods_RemovingStaleAndAddingNew()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var staleId = Guid.NewGuid();
        var model = new TeamPersistenceModel
        {
            IdentityPeriods =
            [
                new TeamIdentityPeriodPersistenceModel { Id = staleId, Nickname = "Stale" }
            ]
        };

        // Act
        _sut.Map(team, model);

        // Assert
        Assert.That(model.IdentityPeriods, Has.Count.EqualTo(1));
        Assert.That(model.IdentityPeriods.Any(p => p.Id == staleId), Is.False, "Stale period should be removed");
        Assert.That(model.IdentityPeriods[0].Nickname, Is.EqualTo("Red Sox"));
    }

    [Test]
    public void Map_ShouldMapPrimaryAlias()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var model = new TeamPersistenceModel();

        // Act
        _sut.Map(team, model);

        // Assert
        Assert.That(model.Aliases, Has.Count.EqualTo(1));
        var primary = model.Aliases.Single(a => a.IsPrimary);
        Assert.That(primary.Value, Is.EqualTo("Boston Red Sox"));
        Assert.That(primary.TeamId, Is.EqualTo(team.Id.Value));
    }

    [Test]
    public void Map_ShouldReconcileAliases_RemovingStaleAndAddingNew()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        team.AddAlias("BoSox", source: "test");
        var staleAliasId = Guid.NewGuid();
        var primaryId = team.Aliases.Single(a => a.IsPrimary).Id.Value;

        var model = new TeamPersistenceModel
        {
            Aliases =
            [
                new TeamAliasPersistenceModel { Id = primaryId, Value = "Old Primary", IsPrimary = true },
                new TeamAliasPersistenceModel { Id = staleAliasId, Value = "Stale Alias" }
            ]
        };

        // Act
        _sut.Map(team, model);

        // Assert
        Assert.That(model.Aliases, Has.Count.EqualTo(2), "Primary + BoSox");
        Assert.That(model.Aliases.Any(a => a.Value == "Boston Red Sox"), Is.True, "Primary should be updated");
        Assert.That(model.Aliases.Any(a => a.Value == "BoSox"), Is.True, "New alias should be added");
        Assert.That(model.Aliases.Any(a => a.Id == staleAliasId), Is.False, "Stale alias should be removed");
    }

    [Test]
    public void Map_ShouldReconcileExternalIds()
    {
        // Arrange
        var team = TeamBuilder.WithExternalId(TeamExternalIdSource.MlbStatsApi, "111");
        var model = new TeamPersistenceModel
        {
            ExternalIds =
            [
                new TeamExternalIdPersistenceModel { Source = (int)TeamExternalIdSource.Retrosheet, Value = "BOS" }
            ]
        };

        // Act
        _sut.Map(team, model);

        // Assert
        Assert.That(model.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(model.ExternalIds[0].Source, Is.EqualTo((int)TeamExternalIdSource.MlbStatsApi));
        Assert.That(model.ExternalIds[0].Value, Is.EqualTo("111"));
    }

    [Test]
    public void Map_ShouldMapChangeReasonAsNull_ForFoundingPeriod()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var model = new TeamPersistenceModel();

        // Act
        _sut.Map(team, model);

        // Assert
        Assert.That(model.IdentityPeriods[0].ChangeReason, Is.Null);
    }
}
