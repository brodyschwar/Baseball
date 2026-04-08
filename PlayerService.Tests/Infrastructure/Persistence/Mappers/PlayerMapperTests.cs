using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Persistence.Mappers;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Tests.Builders;
using NUnit.Framework;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Infrastructure.Persistence.Mappers;

[TestFixture]
public class PlayerMapperTests
{
    private PlayerMapper _sut;

    [SetUp]
    public void SetUp()
    {
        _sut = new PlayerMapper();
    }

    [Test]
    public void Map_ShouldMapCoreAttributes()
    {
        // Arrange
        var player = PlayerBuilder.Active("Shohei", "Ohtani");
        var model = new PlayerPersistenceModel();

        // Act
        _sut.Map(player, model);

        // Assert
        Assert.That(model.Id, Is.EqualTo(player.Id.Value));
        Assert.That(model.FirstName, Is.EqualTo(player.Name.First));
        Assert.That(model.LastName, Is.EqualTo(player.Name.Last));
        Assert.That(model.DateOfBirth, Is.EqualTo(player.DateOfBirth));
        Assert.That(model.BirthCity, Is.EqualTo(player.BirthCity.City));
        Assert.That(model.BirthCountry, Is.EqualTo(player.BirthCity.Country));
        Assert.That(model.BattingHandedness, Is.EqualTo((int)player.BattingHandedness));
        Assert.That(model.ThrowingHandedness, Is.EqualTo((int)player.ThrowingHandedness));
        Assert.That(model.HeightInches, Is.EqualTo(player.HeightInches));
        Assert.That(model.DebutDate, Is.EqualTo(player.DebutDate));
    }

    [Test]
    public void Map_ShouldReconcileAliases_WhenAddingUpdatingAndRemoving()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        // Add a nickname
        player.AddAlias("Shotime", source: "test");
        var nicknameId = player.Aliases.First(a => !a.IsPrimary).Id.Value;
        
        // Initial model has an alias that should be removed, and the primary that should be updated
        var model = new PlayerPersistenceModel
        {
            Aliases =
            [
                new PlayerAliasPersistenceModel { Id = player.Aliases.First(a => a.IsPrimary).Id.Value, Value = "Old Primary" },
                new PlayerAliasPersistenceModel { Id = Guid.NewGuid(), Value = "To Be Removed" }
            ]
        };

        // Act
        _sut.Map(player, model);

        // Assert
        Assert.That(model.Aliases, Has.Count.EqualTo(2));
        Assert.That(model.Aliases.Any(a => a.Value == "Shohei Ohtani"), Is.True, "Primary alias should be updated");
        Assert.That(model.Aliases.Any(a => a.Value == "Shotime"), Is.True, "New nickname should be added");
        Assert.That(model.Aliases.Any(a => a.Value == "To Be Removed"), Is.False, "Old alias should be removed");
    }

    [Test]
    public void Map_ShouldReconcileStatusPeriods()
    {
        // Arrange
        // PlayerBuilder.Active() uses default statusEffectiveFrom which is today's date (DateTime.UtcNow)
        var player = PlayerBuilder.Active();
        var nextYear = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1));
        player.ChangeStatus(PlayerStatus.Retired, nextYear);
        
        var model = new PlayerPersistenceModel();

        // Act
        _sut.Map(player, model);

        // Assert
        Assert.That(model.StatusPeriods, Has.Count.EqualTo(2));
        Assert.That(model.StatusPeriods.Any(p => p.Status == (int)PlayerStatus.Active), Is.True);
        Assert.That(model.StatusPeriods.Any(p => p.Status == (int)PlayerStatus.Retired), Is.True);
    }

    [Test]
    public void Map_ShouldReconcileExternalIds()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        player.AssignExternalId(new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "mlb-123"));
        
        var model = new PlayerPersistenceModel
        {
            ExternalIds =
            [
                new PlayerExternalIdPersistenceModel { Source = (int)PlayerExternalIdSource.Retrosheet, Value = "retro-456" }
            ]
        };

        // Act
        _sut.Map(player, model);

        // Assert
        Assert.That(model.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(model.ExternalIds[0].Source, Is.EqualTo((int)PlayerExternalIdSource.MlbStatsApi));
        Assert.That(model.ExternalIds[0].Value, Is.EqualTo("mlb-123"));
    }
}
