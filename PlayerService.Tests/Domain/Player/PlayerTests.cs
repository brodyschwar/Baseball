using Microsoft.Extensions.Time.Testing;
using PlayerService.Domain.Enums;
using PlayerService.Domain.Events;
using PlayerService.Domain.Player;
using PlayerService.Domain.ValueObjects;
using PlayerService.Tests.Builders;

namespace PlayerService.Tests.Domain.Player;

[TestFixture]
public class PlayerTests
{
    [Test]
    public void TestRegister_WhenValid_ReturnsPlayerAndRaisesEvents()
    {
        var name = new FullName("Shohei", "Ohtani");
        var dob = new DateOnly(1994, 7, 5);
        var city = new BirthCity("Oshu", "Japan");

        var result = PlayerService.Domain.Player.Player.Register(
            name, dob, city, BattingHandedness.Left, ThrowingHandedness.Right);

        Assert.That(result.IsError, Is.False);
        var player = result.Value;
        Assert.That(player.Name, Is.EqualTo(name));
        Assert.That(player.DateOfBirth, Is.EqualTo(dob));
        Assert.That(player.CurrentStatus, Is.EqualTo(PlayerStatus.Active));
        Assert.That(player.Aliases, Has.Exactly(1).Matches<PlayerAlias>(a => a.IsPrimary && a.Value == name.Display));
        Assert.That(player.DomainEvents, Has.Some.InstanceOf<PlayerRegistered>());
    }

    [Test]
    public void TestRegister_WhenDobInFuture_ReturnsValidationError()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));
        var futureDob = new DateOnly(2026, 4, 9);
        var result = PlayerService.Domain.Player.Player.Register(
            new FullName("A", "B"), futureDob, new BirthCity("C", "D"),
            BattingHandedness.Left, ThrowingHandedness.Right,
            timeProvider: fakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.DateOfBirthInFuture"));
    }

    [Test]
    public void TestAddAlias_WhenNew_AddsAliasAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        player.ClearDomainEvents();

        var result = player.AddAlias("Sho-time", "manual");

        Assert.That(result.IsError, Is.False);
        Assert.That(player.Aliases, Has.Some.Matches<PlayerAlias>(a => a.Value == "Sho-time"));
        Assert.That(player.DomainEvents, Has.Some.InstanceOf<PlayerAliasAdded>());
    }

    [Test]
    public void TestAddAlias_WhenDuplicateNormalized_IsIdempotent()
    {
        var player = PlayerBuilder.Active();
        var id1 = player.AddAlias("Sho-time").Value;
        player.ClearDomainEvents();

        var id2 = player.AddAlias("SHO-TIME");

        Assert.That(id2.IsError, Is.False);
        Assert.That(id2.Value, Is.EqualTo(id1));
        Assert.That(player.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestAssignExternalId_WhenNewSource_AddsAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        player.ClearDomainEvents();

        var externalId = new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "12345");
        var result = player.AssignExternalId(externalId);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.ExternalIds, Contains.Item(externalId));
        Assert.That(player.DomainEvents, Has.Some.InstanceOf<PlayerExternalIdAssigned>());
    }

    [Test]
    public void TestAssignExternalId_WhenSourceAlreadyAssigned_ReturnsConflict()
    {
        var player = PlayerBuilder.Active();
        player.AssignExternalId(new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "111"));

        var result = player.AssignExternalId(new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "222"));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Conflict));
    }

    [Test]
    public void TestChangeStatus_WhenValidTransition_UpdatesStatusAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        var effectiveFrom = player.StatusHistory.First().EffectiveFrom.AddDays(1);
        player.ClearDomainEvents();

        var result = player.ChangeStatus(PlayerStatus.Retired, effectiveFrom);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.CurrentStatus, Is.EqualTo(PlayerStatus.Retired));
        Assert.That(player.StatusHistory, Has.Exactly(2).Items);
        Assert.That(player.DomainEvents, Has.Some.InstanceOf<PlayerStatusChanged>());
    }

    [Test]
    public void TestChangeStatus_WhenTransitioningToSameStatus_IsIdempotent()
    {
        var player = PlayerBuilder.Active();
        player.ClearDomainEvents();

        var result = player.ChangeStatus(PlayerStatus.Active, player.StatusHistory.First().EffectiveFrom);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.CurrentStatus, Is.EqualTo(PlayerStatus.Active));
        Assert.That(player.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestChangeStatus_WhenCurrentStatusIsDeceased_ReturnsValidationError()
    {
        var player = PlayerBuilder.Deceased();
        player.ClearDomainEvents();

        var result = player.ChangeStatus(PlayerStatus.Active, new DateOnly(1941, 6, 3));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.InvalidStatusTransition"));
        Assert.That(player.CurrentStatus, Is.EqualTo(PlayerStatus.Deceased));
        Assert.That(player.DomainEvents, Is.Empty);
    }

    [TestCase(PlayerStatus.Active)]
    [TestCase(PlayerStatus.Inactive)]
    [TestCase(PlayerStatus.Retired)]
    [TestCase(PlayerStatus.Deceased)]
    public void TestChangeStatus_WhenCurrentStatusIsDeceased_BlocksAllTransitions(PlayerStatus target)
    {
        var player = PlayerBuilder.Deceased();

        var result = player.ChangeStatus(target, new DateOnly(1941, 6, 3));

        // All transitions away from Deceased are blocked — including the idempotent same-status case,
        // because a deceased player has no valid future state.
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.InvalidStatusTransition"));
    }

    [Test]
    public void TestChangeStatus_WhenEffectiveDateBeforeCurrentPeriodStart_ReturnsValidationError()
    {
        var player = PlayerBuilder.Retired();

        var retiredFrom = player.StatusHistory.Last().EffectiveFrom;
        var result = player.ChangeStatus(PlayerStatus.Active, retiredFrom.AddDays(-1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.StatusEffectiveBeforeCurrentPeriod"));
    }

    [Test]
    public void TestWasActiveOn_WhenDateCoveredByNonActivePeriod_ReturnsFalse()
    {
        var player = PlayerService.Domain.Player.Player.Register(
            new FullName("A", "B"),
            new DateOnly(1990, 1, 1),
            new BirthCity("C", "D"),
            BattingHandedness.Left,
            ThrowingHandedness.Right,
            statusEffectiveFrom: new DateOnly(2010, 1, 1)).Value;
        player.ChangeStatus(PlayerStatus.Inactive, new DateOnly(2020, 6, 1));

        Assert.That(player.WasActiveOn(new DateOnly(2020, 6, 1)), Is.False);
        Assert.That(player.WasActiveOn(new DateOnly(2025, 1, 1)), Is.False);
        Assert.That(player.GetStatusOn(new DateOnly(2020, 6, 1)), Is.EqualTo(PlayerStatus.Inactive));
    }

    [Test]
    public void TestPromoteAliasToPrimary_WhenAliasExists_SwapsPrimaryButDoesNotRenamePlayer()
    {
        var player = PlayerBuilder.Active("Shohei", "Ohtani");
        var aliasId = player.AddAlias("Sho Ohtani").Value;
        player.ClearDomainEvents();

        var result = player.PromoteAliasToPrimary(aliasId);

        Assert.That(result.IsError, Is.False);
        var primary = player.Aliases.Single(a => a.IsPrimary);
        Assert.That(primary.Id, Is.EqualTo(aliasId));
        Assert.That(player.Name.Display, Is.EqualTo("Shohei Ohtani"));
        Assert.That(player.DomainEvents, Has.Some.InstanceOf<PlayerAliasPromoted>());
    }

    [Test]
    public void TestPromoteAliasToPrimary_WhenAliasMissing_ReturnsNotFound()
    {
        var player = PlayerBuilder.Active();
        var result = player.PromoteAliasToPrimary(PlayerAliasId.New());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.NotFound));
    }

    [Test]
    public void TestWasActiveOn_WhenDateInRange_ReturnsTrue()
    {
        var player = PlayerService.Domain.Player.Player.Register(
            new FullName("A", "B"),
            new DateOnly(1990, 1, 1),
            new BirthCity("C", "D"),
            BattingHandedness.Left,
            ThrowingHandedness.Right,
            statusEffectiveFrom: new DateOnly(2010, 1, 1)).Value;

        Assert.That(player.WasActiveOn(new DateOnly(2010, 1, 1)), Is.True);
        Assert.That(player.WasActiveOn(new DateOnly(2025, 1, 1)), Is.True);
        Assert.That(player.WasActiveOn(new DateOnly(2009, 12, 31)), Is.False);
    }

    [Test]
    public void TestGetStatusOn_WhenDateCoveredByInactivePeriod_ReturnsThatStatus()
    {
        var player = PlayerService.Domain.Player.Player.Register(
            new FullName("A", "B"),
            new DateOnly(1990, 1, 1),
            new BirthCity("C", "D"),
            BattingHandedness.Left,
            ThrowingHandedness.Right,
            statusEffectiveFrom: new DateOnly(2010, 1, 1)).Value;
        player.ChangeStatus(PlayerStatus.Retired, new DateOnly(2024, 1, 1));

        Assert.That(player.GetStatusOn(new DateOnly(2024, 6, 1)), Is.EqualTo(PlayerStatus.Retired));
        Assert.That(player.GetStatusOn(new DateOnly(1900, 1, 1)), Is.Null);
    }

    [Test]
    public void TestUpdateCoreAttributes_WhenChanged_RaisesEvent()
    {
        var player = PlayerBuilder.Active();
        player.ClearDomainEvents();

        var result = player.UpdateCoreAttributes(newHeightInches: 77);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.HeightInches, Is.EqualTo(77));
        Assert.That(player.DomainEvents, Has.Some.InstanceOf<PlayerCoreAttributesUpdated>());
    }

    [Test]
    public void TestRemoveAlias_WhenNotPrimary_RemovesAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        var aliasId = player.AddAlias("Sho-time").Value;
        player.ClearDomainEvents();

        var result = player.RemoveAlias(aliasId);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.Aliases, Has.None.Matches<PlayerAlias>(a => a.Id == aliasId));
        Assert.That(player.DomainEvents, Has.Some.InstanceOf<PlayerAliasRemoved>());
    }

    [Test]
    public void TestRemoveAlias_WhenPrimary_ReturnsConflict()
    {
        var player = PlayerBuilder.Active();
        var primaryId = player.Aliases.Single(a => a.IsPrimary).Id;

        var result = player.RemoveAlias(primaryId);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Conflict));
    }

    [Test]
    public void TestRemoveExternalId_WhenExists_RemovesAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        player.AssignExternalId(new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "123"));
        player.ClearDomainEvents();

        var result = player.RemoveExternalId(PlayerExternalIdSource.MlbStatsApi);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.ExternalIds, Is.Empty);
        Assert.That(player.DomainEvents, Has.Some.InstanceOf<PlayerExternalIdRemoved>());
    }
}
