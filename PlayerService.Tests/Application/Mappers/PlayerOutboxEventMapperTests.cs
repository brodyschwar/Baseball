using PlayerService.Application.Mappers;
using PlayerService.Domain;
using PlayerService.Domain.Enums;
using PlayerService.Domain.Events;
using PlayerService.Domain.ValueObjects;
using Contract = Baseball.Contracts.Player.Events;

namespace PlayerServiceTests.Application.Mappers;

public class PlayerOutboxEventMapperTests
{
    private readonly PlayerOutboxEventMapper _mapper = new();

    [Test]
    public void ToContract_PlayerRegistered_ShouldMapCorrectly()
    {
        // Arrange
        var domainEvent = new PlayerRegistered(
            PlayerId.New(),
            new FullName("Jackie", "Robinson"),
            new DateOnly(1919, 1, 31),
            new BirthCity("Cairo", "GA", "USA"),
            71,
            BattingHandedness.Right,
            ThrowingHandedness.Right,
            new DateOnly(1947, 4, 15),
            [new PlayerExternalId(PlayerExternalIdSource.Retrosheet, "robij101")],
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        Assert.That(result, Is.InstanceOf<Contract.PlayerRegistered>());
        var contract = (Contract.PlayerRegistered)result;
        Assert.That(contract.PlayerId, Is.EqualTo(domainEvent.PlayerId.Value));
        Assert.That(contract.FullName.First, Is.EqualTo(domainEvent.Name.First));
        Assert.That(contract.InitialExternalIds[0].Value, Is.EqualTo(domainEvent.InitialExternalIds[0].Value));
    }

    [Test]
    public void ToContract_PlayerRegistered_WhenThrowingHandednessIsSwitch_ShouldPreserveValue()
    {
        // Arrange
        var domainEvent = new PlayerRegistered(
            PlayerId.New(),
            new FullName("Pat", "Venditte"),
            new DateOnly(1985, 6, 30),
            new BirthCity("Omaha", "NE", "USA"),
            null,
            BattingHandedness.Switch,
            ThrowingHandedness.Switch,
            null,
            [],
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        var contract = (Contract.PlayerRegistered)result;
        Assert.That((int)contract.ThrowingHandedness, Is.EqualTo((int)ThrowingHandedness.Switch));
    }

    [Test]
    public void ToContract_PlayerCoreAttributesUpdated_ShouldMapCorrectly()
    {
        // Arrange
        var domainEvent = new PlayerCoreAttributesUpdated(
            PlayerId.New(),
            new FullName("Jack", "Robinson", "Roosevelt", null),
            72,
            new DateOnly(1947, 4, 16),
            new BirthCity("Cairo", "Georgia", "USA"),
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        Assert.That(result, Is.InstanceOf<Contract.PlayerCoreAttributesUpdated>());
        var contract = (Contract.PlayerCoreAttributesUpdated)result;
        Assert.That(contract.PlayerId, Is.EqualTo(domainEvent.PlayerId.Value));
        Assert.That(contract.FullName.First, Is.EqualTo(domainEvent.Name.First));
    }

    [Test]
    public void ToContract_PlayerExternalIdAssigned_ShouldMapCorrectly()
    {
        // Arrange
        var domainEvent = new PlayerExternalIdAssigned(
            PlayerId.New(),
            PlayerExternalIdSource.MlbStatsApi,
            "42",
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        Assert.That(result, Is.InstanceOf<Contract.PlayerExternalIdAssigned>());
        var contract = (Contract.PlayerExternalIdAssigned)result;
        Assert.That(contract.PlayerId, Is.EqualTo(domainEvent.PlayerId.Value));
        Assert.That((int)contract.Source, Is.EqualTo((int)domainEvent.Source));
        Assert.That(contract.Value, Is.EqualTo(domainEvent.Value));
    }

    [Test]
    public void ToContract_PlayerExternalIdRemoved_ShouldMapCorrectly()
    {
        // Arrange
        var domainEvent = new PlayerExternalIdRemoved(
            PlayerId.New(),
            PlayerExternalIdSource.MlbStatsApi,
            "42",
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        Assert.That(result, Is.InstanceOf<Contract.PlayerExternalIdRemoved>());
        var contract = (Contract.PlayerExternalIdRemoved)result;
        Assert.That(contract.PlayerId, Is.EqualTo(domainEvent.PlayerId.Value));
        Assert.That((int)contract.Source, Is.EqualTo((int)domainEvent.Source));
        Assert.That(contract.Value, Is.EqualTo(domainEvent.Value));
    }

    [Test]
    public void ToContract_PlayerAliasAdded_ShouldMapCorrectly()
    {
        // Arrange
        var domainEvent = new PlayerAliasAdded(
            PlayerId.New(),
            PlayerAliasId.New(),
            "Jackie Robinson",
            "jackie robinson",
            "Historical",
            true,
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        Assert.That(result, Is.InstanceOf<Contract.PlayerAliasAdded>());
        var contract = (Contract.PlayerAliasAdded)result;
        Assert.That(contract.PlayerId, Is.EqualTo(domainEvent.PlayerId.Value));
        Assert.That(contract.AliasId, Is.EqualTo(domainEvent.AliasId.Value));
        Assert.That(contract.Value, Is.EqualTo(domainEvent.Value));
        Assert.That(contract.IsPrimary, Is.True);
    }

    [Test]
    public void ToContract_PlayerAliasRemoved_ShouldMapCorrectly()
    {
        // Arrange
        var domainEvent = new PlayerAliasRemoved(
            PlayerId.New(),
            PlayerAliasId.New(),
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        Assert.That(result, Is.InstanceOf<Contract.PlayerAliasRemoved>());
        var contract = (Contract.PlayerAliasRemoved)result;
        Assert.That(contract.PlayerId, Is.EqualTo(domainEvent.PlayerId.Value));
        Assert.That(contract.AliasId, Is.EqualTo(domainEvent.AliasId.Value));
    }

    [Test]
    public void ToContract_PlayerAliasPromoted_ShouldMapCorrectly()
    {
        // Arrange
        var domainEvent = new PlayerAliasPromoted(
            PlayerId.New(),
            PlayerAliasId.New(),
            PlayerAliasId.New(),
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        Assert.That(result, Is.InstanceOf<Contract.PlayerAliasPromoted>());
        var contract = (Contract.PlayerAliasPromoted)result;
        Assert.That(contract.PlayerId, Is.EqualTo(domainEvent.PlayerId.Value));
        Assert.That(contract.PromotedAliasId, Is.EqualTo(domainEvent.PromotedAliasId.Value));
        Assert.That(contract.DemotedAliasId, Is.EqualTo(domainEvent.DemotedAliasId.Value));
    }

    [Test]
    public void ToContract_PlayerStatusChanged_ShouldMapCorrectly()
    {
        // Arrange
        var domainEvent = new PlayerStatusChanged(
            PlayerId.New(),
            PlayerStatus.Active,
            PlayerStatus.Retired,
            new DateOnly(2023, 1, 1),
            DateTimeOffset.UtcNow);

        // Act
        var result = _mapper.ToContract(domainEvent);

        // Assert
        Assert.That(result, Is.InstanceOf<Contract.PlayerStatusChanged>());
        var contract = (Contract.PlayerStatusChanged)result;
        Assert.That(contract.PlayerId, Is.EqualTo(domainEvent.PlayerId.Value));
        Assert.That((int)contract.PreviousStatus, Is.EqualTo((int)domainEvent.PreviousStatus));
        Assert.That((int)contract.NewStatus, Is.EqualTo((int)domainEvent.NewStatus));
        Assert.That(contract.EffectiveFrom, Is.EqualTo(domainEvent.EffectiveFrom));
    }

    [Test]
    public void ToContract_UnknownEvent_ShouldThrowException()
    {
        // Arrange
        var unknownEvent = new UnknownDomainEvent();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => _mapper.ToContract(unknownEvent));
    }

    private class UnknownDomainEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt => DateTimeOffset.UtcNow;
    }
}
