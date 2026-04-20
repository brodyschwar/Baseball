using PlayerService.Domain.Enums;
using PlayerService.Infrastructure.Persistence.Mappers;
using PlayerService.Infrastructure.Persistence.PersistenceModels;

namespace PlayerServiceTests.Infrastructure.Persistence.Mappers;

[TestFixture]
public class PlayerRehydratorTests
{
    private PlayerRehydrator _sut;

    [SetUp]
    public void SetUp()
    {
        _sut = new PlayerRehydrator();
    }

    [Test]
    public void Rehydrate_WhenThrowingHandednessIsSwitch_ShouldRehydrateCorrectly()
    {
        // Arrange
        var playerId = Guid.NewGuid();
        var model = new PlayerPersistenceModel
        {
            Id = playerId,
            FirstName = "Pat",
            LastName = "Venditte",
            DateOfBirth = new DateOnly(1985, 6, 30),
            BirthCity = "Omaha",
            BirthCountry = "USA",
            BattingHandedness = (int)BattingHandedness.Switch,
            ThrowingHandedness = (int)ThrowingHandedness.Switch,
            Aliases =
            [
                new PlayerAliasPersistenceModel
                {
                    Id = Guid.NewGuid(),
                    PlayerId = playerId,
                    Value = "Pat Venditte",
                    NormalizedValue = "pat venditte",
                    IsPrimary = true
                }
            ],
            StatusPeriods =
            [
                new PlayerStatusPeriodPersistenceModel
                {
                    Id = Guid.NewGuid(),
                    PlayerId = playerId,
                    Status = (int)PlayerStatus.Active,
                    EffectiveFrom = new DateOnly(2015, 4, 7)
                }
            ]
        };

        // Act
        var result = _sut.Rehydrate(model);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.ThrowingHandedness, Is.EqualTo(ThrowingHandedness.Switch));
    }

    [Test]
    public void Rehydrate_ShouldCorrectlyReconstructAggregate()
    {
        // Arrange
        var playerId = Guid.NewGuid();
        var model = new PlayerPersistenceModel
        {
            Id = playerId,
            FirstName = "Shohei",
            LastName = "Ohtani",
            MiddleName = "None",
            Suffix = "Jr.",
            DateOfBirth = new DateOnly(1994, 7, 5),
            BirthCity = "Oshu",
            BirthCountry = "Japan",
            BirthRegion = "Iwate",
            BattingHandedness = (int)BattingHandedness.Left,
            ThrowingHandedness = (int)ThrowingHandedness.Right,
            HeightInches = 76,
            DebutDate = new DateOnly(2018, 3, 29),
            Aliases =
            [
                new PlayerAliasPersistenceModel
                {
                    Id = Guid.NewGuid(),
                    PlayerId = playerId,
                    Value = "Shohei Ohtani",
                    NormalizedValue = "shohei ohtani",
                    IsPrimary = true
                }
            ],
            StatusPeriods =
            [
                new PlayerStatusPeriodPersistenceModel
                {
                    Id = Guid.NewGuid(),
                    PlayerId = playerId,
                    Status = (int)PlayerStatus.Active,
                    EffectiveFrom = new DateOnly(2018, 3, 29)
                }
            ],
            ExternalIds =
            [
                new PlayerExternalIdPersistenceModel
                {
                    PlayerId = playerId,
                    Source = (int)PlayerExternalIdSource.MlbStatsApi,
                    Value = "660271"
                }
            ]
        };

        // Act
        var result = _sut.Rehydrate(model);

        // Assert
        Assert.That(result.IsError, Is.False);
        var player = result.Value;
        
        Assert.That(player.Id.Value, Is.EqualTo(model.Id));
        Assert.That(player.Name.First, Is.EqualTo(model.FirstName));
        Assert.That(player.Name.Last, Is.EqualTo(model.LastName));
        Assert.That(player.Name.Middle, Is.EqualTo(model.MiddleName));
        Assert.That(player.Name.Suffix, Is.EqualTo(model.Suffix));
        Assert.That(player.DateOfBirth, Is.EqualTo(model.DateOfBirth));
        Assert.That(player.BirthCity.City, Is.EqualTo(model.BirthCity));
        Assert.That(player.BattingHandedness, Is.EqualTo(BattingHandedness.Left));
        Assert.That(player.ThrowingHandedness, Is.EqualTo(ThrowingHandedness.Right));
        Assert.That(player.HeightInches, Is.EqualTo(model.HeightInches));
        Assert.That(player.DebutDate, Is.EqualTo(model.DebutDate));
        
        Assert.That(player.Aliases, Has.Count.EqualTo(1));
        Assert.That(player.Aliases.First().Value, Is.EqualTo("Shohei Ohtani"));
        
        Assert.That(player.StatusHistory, Has.Count.EqualTo(1));
        Assert.That(player.StatusHistory.First().Status, Is.EqualTo(PlayerStatus.Active));
        
        Assert.That(player.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(player.ExternalIds.First().Source, Is.EqualTo(PlayerExternalIdSource.MlbStatsApi));
        Assert.That(player.ExternalIds.First().Value, Is.EqualTo("660271"));
    }
}
