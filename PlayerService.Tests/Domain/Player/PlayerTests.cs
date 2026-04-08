using PlayerService.Domain;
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
        
        var player = PlayerService.Domain.Player.Player.Register(name, dob, city, BattingHandedness.Left, ThrowingHandedness.Right);

        Assert.That(player.Name, Is.EqualTo(name));
        Assert.That(player.DateOfBirth, Is.EqualTo(dob));
        Assert.That(player.CurrentStatus, Is.EqualTo(PlayerStatus.Active));
        Assert.That(player.Aliases, Has.Exactly(1).Matches<PlayerAlias>(a => a.IsPrimary && a.Value == name.Display));
        
        var events = player.PullDomainEvents();
        Assert.That(events, Has.Some.InstanceOf<PlayerRegistered>());
    }

    [Test]
    public void TestRegister_WhenDobInFuture_ThrowsDomainException()
    {
        var futureDob = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        Assert.Throws<DomainException>(() => 
            PlayerService.Domain.Player.Player.Register(new FullName("A", "B"), futureDob, new BirthCity("C", "D"), BattingHandedness.Left, ThrowingHandedness.Right));
    }

    [Test]
    public void TestAddAlias_WhenNew_AddsAliasAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        player.PullDomainEvents(); // Clear registration events

        var result = player.AddAlias("Sho-time", "manual");

        Assert.That(player.Aliases, Has.Some.Matches<PlayerAlias>(a => a.Value == "Sho-time"));
        Assert.That(player.PullDomainEvents(), Has.Some.InstanceOf<PlayerAliasAdded>());
    }

    [Test]
    public void TestAddAlias_WhenDuplicateNormalized_IsIdempotent()
    {
        var player = PlayerBuilder.Active();
        var id1 = player.AddAlias("Sho-time");
        player.PullDomainEvents();

        var id2 = player.AddAlias("SHO-TIME");

        Assert.That(id2, Is.EqualTo(id1));
        Assert.That(player.PullDomainEvents(), Is.Empty);
    }

    [Test]
    public void TestAssignExternalId_WhenNewSource_AddsAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        player.PullDomainEvents();

        var externalId = new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "12345");
        player.AssignExternalId(externalId);

        Assert.That(player.ExternalIds, Contains.Item(externalId));
        Assert.That(player.PullDomainEvents(), Has.Some.InstanceOf<PlayerExternalIdAssigned>());
    }

    [Test]
    public void TestChangeStatus_WhenValidTransition_UpdatesStatusAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        var effectiveFrom = DateOnly.FromDateTime(DateTime.UtcNow);
        player.PullDomainEvents();

        player.ChangeStatus(PlayerStatus.Retired, effectiveFrom);

        Assert.That(player.CurrentStatus, Is.EqualTo(PlayerStatus.Retired));
        Assert.That(player.StatusHistory, Has.Exactly(2).Items);
        Assert.That(player.PullDomainEvents(), Has.Some.InstanceOf<PlayerStatusChanged>());
    }

    [Test]
    public void TestChangeStatus_WhenTransitioningToSameStatus_IsIdempotent()
    {
        var player = PlayerBuilder.Active();
        player.PullDomainEvents();

        player.ChangeStatus(PlayerStatus.Active, DateOnly.FromDateTime(DateTime.UtcNow));
        
        Assert.That(player.CurrentStatus, Is.EqualTo(PlayerStatus.Active));
        Assert.That(player.PullDomainEvents(), Is.Empty);
    }

    [Test]
    public void TestPromoteAliasToPrimary_WhenAliasExists_SwapsPrimaryButDoesNotRenamePlayer()
    {
        // Renaming the player updates the primary alias, but promoting an alias does NOT
        // automatically rename the player in the current implementation.
        // If it should, Player.cs needs to be updated.
        var player = PlayerBuilder.Active("Shohei", "Ohtani");
        var aliasId = player.AddAlias("Sho Ohtani");
        player.PullDomainEvents();

        player.PromoteAliasToPrimary(aliasId);

        var primary = player.Aliases.Single(a => a.IsPrimary);
        Assert.That(primary.Id, Is.EqualTo(aliasId));
        // Note: FullName remains "Shohei Ohtani" unless we decide it should change.
        Assert.That(player.Name.Display, Is.EqualTo("Shohei Ohtani")); 
        Assert.That(player.PullDomainEvents(), Has.Some.InstanceOf<PlayerAliasPromoted>());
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
            statusEffectiveFrom: new DateOnly(2010, 1, 1));

        Assert.That(player.WasActiveOn(new DateOnly(2010, 1, 1)), Is.True);
        Assert.That(player.WasActiveOn(new DateOnly(2025, 1, 1)), Is.True);
        Assert.That(player.WasActiveOn(new DateOnly(2009, 12, 31)), Is.False);
    }
    [Test]
    public void TestUpdateCoreAttributes_WhenChanged_RaisesEvent()
    {
        var player = PlayerBuilder.Active();
        player.PullDomainEvents();

        player.UpdateCoreAttributes(newHeightInches: 77);

        Assert.That(player.HeightInches, Is.EqualTo(77));
        Assert.That(player.PullDomainEvents(), Has.Some.InstanceOf<PlayerCoreAttributesUpdated>());
    }

    [Test]
    public void TestRemoveAlias_WhenNotPrimary_RemovesAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        var aliasId = player.AddAlias("Sho-time");
        player.PullDomainEvents();

        player.RemoveAlias(aliasId);

        Assert.That(player.Aliases, Has.None.Matches<PlayerAlias>(a => a.Id == aliasId));
        Assert.That(player.PullDomainEvents(), Has.Some.InstanceOf<PlayerAliasRemoved>());
    }

    [Test]
    public void TestRemoveAlias_WhenPrimary_ThrowsDomainException()
    {
        var player = PlayerBuilder.Active();
        var primaryId = player.Aliases.Single(a => a.IsPrimary).Id;

        Assert.Throws<DomainException>(() => player.RemoveAlias(primaryId));
    }

    [Test]
    public void TestRemoveExternalId_WhenExists_RemovesAndRaisesEvent()
    {
        var player = PlayerBuilder.Active();
        player.AssignExternalId(new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "123"));
        player.PullDomainEvents();

        player.RemoveExternalId(PlayerExternalIdSource.MlbStatsApi);

        Assert.That(player.ExternalIds, Is.Empty);
        Assert.That(player.PullDomainEvents(), Has.Some.InstanceOf<PlayerExternalIdRemoved>());
    }
}
