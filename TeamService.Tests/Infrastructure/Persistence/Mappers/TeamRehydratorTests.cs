using TeamService.Domain.Enums;
using TeamService.Infrastructure.Persistence.Mappers;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamServiceTests.Builders;

namespace TeamServiceTests.Infrastructure.Persistence.Mappers;

[TestFixture]
public class TeamRehydratorTests
{
    private TeamRehydrator _sut;

    [SetUp]
    public void SetUp()
    {
        _sut = new TeamRehydrator();
    }

    [Test]
    public void Rehydrate_ShouldCorrectlyReconstructAggregate()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var aliasId = Guid.NewGuid();

        var model = new TeamPersistenceModel
        {
            Id = teamId,
            IdentityPeriods =
            [
                new TeamIdentityPeriodPersistenceModel
                {
                    Id            = periodId,
                    TeamId        = teamId,
                    City          = "Boston",
                    Nickname      = "Red Sox",
                    Abbreviation  = "BOS",
                    ChangeReason  = null,
                    EffectiveFrom = new DateOnly(1901, 4, 26),
                    EffectiveTo   = null
                }
            ],
            Aliases =
            [
                new TeamAliasPersistenceModel
                {
                    Id              = aliasId,
                    TeamId          = teamId,
                    Value           = "Boston Red Sox",
                    NormalizedValue = "boston red sox",
                    Source          = null,
                    IsPrimary       = true
                }
            ],
            ExternalIds =
            [
                new TeamExternalIdPersistenceModel
                {
                    TeamId = teamId,
                    Source = (int)TeamExternalIdSource.MlbStatsApi,
                    Value  = "111"
                }
            ]
        };

        // Act
        var result = _sut.Rehydrate(model);

        // Assert
        Assert.That(result.IsError, Is.False);
        var team = result.Value;

        Assert.That(team.Id.Value, Is.EqualTo(teamId));

        Assert.That(team.IdentityHistory, Has.Count.EqualTo(1));
        var period = team.IdentityHistory[0];
        Assert.That(period.Id.Value, Is.EqualTo(periodId));
        Assert.That(period.City, Is.EqualTo("Boston"));
        Assert.That(period.Nickname, Is.EqualTo("Red Sox"));
        Assert.That(period.Abbreviation, Is.EqualTo("BOS"));
        Assert.That(period.ChangeReason, Is.Null);
        Assert.That(period.EffectiveFrom, Is.EqualTo(new DateOnly(1901, 4, 26)));
        Assert.That(period.EffectiveTo, Is.Null);

        Assert.That(team.Aliases, Has.Count.EqualTo(1));
        var alias = team.Aliases[0];
        Assert.That(alias.Id.Value, Is.EqualTo(aliasId));
        Assert.That(alias.Value, Is.EqualTo("Boston Red Sox"));
        Assert.That(alias.NormalizedValue, Is.EqualTo("boston red sox"));
        Assert.That(alias.IsPrimary, Is.True);

        Assert.That(team.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(team.ExternalIds[0].Source, Is.EqualTo(TeamExternalIdSource.MlbStatsApi));
        Assert.That(team.ExternalIds[0].Value, Is.EqualTo("111"));
    }

    [Test]
    public void Rehydrate_ShouldHandleMultipleIdentityPeriods_OrderedByEffectiveFrom()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var model = new TeamPersistenceModel
        {
            Id = teamId,
            IdentityPeriods =
            [
                new TeamIdentityPeriodPersistenceModel
                {
                    Id            = Guid.NewGuid(),
                    TeamId        = teamId,
                    City          = "Washington",
                    Nickname      = "Nationals",
                    Abbreviation  = "WSN",
                    ChangeReason  = (int)IdentityChangeReason.Relocation,
                    EffectiveFrom = new DateOnly(2005, 4, 4),
                    EffectiveTo   = null
                },
                new TeamIdentityPeriodPersistenceModel
                {
                    Id            = Guid.NewGuid(),
                    TeamId        = teamId,
                    City          = "Montreal",
                    Nickname      = "Expos",
                    Abbreviation  = "MON",
                    ChangeReason  = null,
                    EffectiveFrom = new DateOnly(1969, 4, 8),
                    EffectiveTo   = new DateOnly(2005, 4, 4)
                }
            ],
            Aliases =
            [
                new TeamAliasPersistenceModel
                {
                    Id = Guid.NewGuid(), TeamId = teamId,
                    Value = "Washington Nationals", NormalizedValue = "washington nationals", IsPrimary = true
                }
            ],
            ExternalIds = []
        };

        // Act
        var result = _sut.Rehydrate(model);

        // Assert
        Assert.That(result.IsError, Is.False);
        var team = result.Value;

        Assert.That(team.IdentityHistory, Has.Count.EqualTo(2));
        // Founding period should come first (ordered by EffectiveFrom)
        Assert.That(team.IdentityHistory[0].Nickname, Is.EqualTo("Expos"));
        Assert.That(team.IdentityHistory[1].Nickname, Is.EqualTo("Nationals"));

        var current = team.CurrentIdentity;
        Assert.That(current.Nickname, Is.EqualTo("Nationals"));
        Assert.That(current.ChangeReason, Is.EqualTo(IdentityChangeReason.Relocation));
    }

    [Test]
    public void Rehydrate_ShouldNotRaiseDomainEvents()
    {
        // Arrange
        var teamId = Guid.NewGuid();
        var model = new TeamPersistenceModel
        {
            Id = teamId,
            IdentityPeriods =
            [
                new TeamIdentityPeriodPersistenceModel
                {
                    Id = Guid.NewGuid(), TeamId = teamId, Nickname = "Red Sox", Abbreviation = "BOS",
                    EffectiveFrom = new DateOnly(1901, 4, 26)
                }
            ],
            Aliases =
            [
                new TeamAliasPersistenceModel
                {
                    Id = Guid.NewGuid(), TeamId = teamId,
                    Value = "Red Sox", NormalizedValue = "red sox", IsPrimary = true
                }
            ],
            ExternalIds = []
        };

        // Act
        var result = _sut.Rehydrate(model);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.DomainEvents, Is.Empty, "Rehydration must not raise domain events");
    }

    [Test]
    public void Rehydrate_RoundTrip_ShouldPreserveAllState()
    {
        // Arrange — build a rich aggregate via domain factories
        var mapper = new TeamMapper();
        var original = TeamBuilder.Angels();

        var model = new TeamPersistenceModel { Id = original.Id.Value };
        mapper.Map(original, model);

        // Act — rehydrate from the mapped model
        var result = _sut.Rehydrate(model);

        // Assert
        Assert.That(result.IsError, Is.False);
        var rehydrated = result.Value;

        Assert.That(rehydrated.Id, Is.EqualTo(original.Id));
        Assert.That(rehydrated.IdentityHistory.Count, Is.EqualTo(original.IdentityHistory.Count));
        Assert.That(rehydrated.Aliases.Count, Is.EqualTo(original.Aliases.Count));
        Assert.That(rehydrated.ExternalIds.Count, Is.EqualTo(original.ExternalIds.Count));

        // Current identity should match
        Assert.That(rehydrated.CurrentIdentity.Nickname, Is.EqualTo(original.CurrentIdentity.Nickname));
        Assert.That(rehydrated.CurrentIdentity.City, Is.EqualTo(original.CurrentIdentity.City));
        Assert.That(rehydrated.CurrentIdentity.Abbreviation, Is.EqualTo(original.CurrentIdentity.Abbreviation));
    }
}
