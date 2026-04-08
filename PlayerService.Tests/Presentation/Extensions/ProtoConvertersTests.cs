using Baseball.Contracts.Player.V1;
using NUnit.Framework;
using PlayerService.Domain.Enums;
using PlayerService.Presentation.Extensions;
using DomainEnums = PlayerService.Domain.Enums;
using DomainVo = PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Presentation.Extensions;

[TestFixture]
public class ProtoConvertersTests
{
    [Test]
    public void IsUnset_ShouldReturnTrue_WhenNullOrZero()
    {
        Date? nullDate = null;
        var zeroDate = new Date { Year = 0, Month = 0, Day = 0 };
        var validDate = new Date { Year = 2020, Month = 1, Day = 1 };

        Assert.That(nullDate.IsUnset(), Is.True);
        Assert.That(zeroDate.IsUnset(), Is.True);
        Assert.That(validDate.IsUnset(), Is.False);
    }

    [Test]
    public void ToDateOnly_ShouldMapCorrectly()
    {
        var proto = new Date { Year = 1990, Month = 5, Day = 15 };
        var result = proto.ToDateOnly();

        Assert.That(result, Is.EqualTo(new DateOnly(1990, 5, 15)));
    }

    [Test]
    public void ToProtoDate_ShouldMapCorrectly()
    {
        var domain = new DateOnly(1990, 5, 15);
        var result = domain.ToProtoDate();

        Assert.That(result.Year, Is.EqualTo(1990));
        Assert.That(result.Month, Is.EqualTo(5));
        Assert.That(result.Day, Is.EqualTo(15));
    }

    [Test]
    public void FullName_ShouldMapBidirectionally()
    {
        var proto = new FullName { First = "John", Middle = "Quincy", Last = "Adams", Suffix = "Jr." };
        var domain = proto.ToDomain();

        Assert.Multiple(() =>
        {
            Assert.That(domain.First, Is.EqualTo("John"));
            Assert.That(domain.Middle, Is.EqualTo("Quincy"));
            Assert.That(domain.Last, Is.EqualTo("Adams"));
            Assert.That(domain.Suffix, Is.EqualTo("Jr."));
        });

        var backToProto = domain.ToProto();
        Assert.Multiple(() =>
        {
            Assert.That(backToProto.First, Is.EqualTo("John"));
            Assert.That(backToProto.Middle, Is.EqualTo("Quincy"));
            Assert.That(backToProto.Last, Is.EqualTo("Adams"));
            Assert.That(backToProto.Suffix, Is.EqualTo("Jr."));
        });
    }

    [Test]
    public void BirthCity_ShouldMapBidirectionally()
    {
        var proto = new BirthCity { City = "New York", Region = "NY", Country = "USA" };
        var domain = proto.ToDomain();

        Assert.Multiple(() =>
        {
            Assert.That(domain.City, Is.EqualTo("New York"));
            Assert.That(domain.Region, Is.EqualTo("NY"));
            Assert.That(domain.Country, Is.EqualTo("USA"));
        });

        var backToProto = domain.ToProto();
        Assert.Multiple(() =>
        {
            Assert.That(backToProto.City, Is.EqualTo("New York"));
            Assert.That(backToProto.Region, Is.EqualTo("NY"));
            Assert.That(backToProto.Country, Is.EqualTo("USA"));
        });
    }

    [Test]
    [TestCase(Baseball.Contracts.Player.V1.BattingHandedness.Left, DomainEnums.BattingHandedness.Left)]
    [TestCase(Baseball.Contracts.Player.V1.BattingHandedness.Right, DomainEnums.BattingHandedness.Right)]
    [TestCase(Baseball.Contracts.Player.V1.BattingHandedness.Switch, DomainEnums.BattingHandedness.Switch)]
    public void BattingHandedness_ShouldMapCorrectly(Baseball.Contracts.Player.V1.BattingHandedness proto, DomainEnums.BattingHandedness expected)
    {
        Assert.That(proto.ToDomain(), Is.EqualTo(expected));
        Assert.That(expected.ToProto(), Is.EqualTo(proto));
    }

    [Test]
    [TestCase(Baseball.Contracts.Player.V1.ThrowingHandedness.Left, DomainEnums.ThrowingHandedness.Left)]
    [TestCase(Baseball.Contracts.Player.V1.ThrowingHandedness.Right, DomainEnums.ThrowingHandedness.Right)]
    public void ThrowingHandedness_ShouldMapCorrectly(Baseball.Contracts.Player.V1.ThrowingHandedness proto, DomainEnums.ThrowingHandedness expected)
    {
        Assert.That(proto.ToDomain(), Is.EqualTo(expected));
        Assert.That(expected.ToProto(), Is.EqualTo(proto));
    }

    [Test]
    [TestCase(Baseball.Contracts.Player.V1.PlayerStatus.Active, DomainEnums.PlayerStatus.Active)]
    [TestCase(Baseball.Contracts.Player.V1.PlayerStatus.Inactive, DomainEnums.PlayerStatus.Inactive)]
    [TestCase(Baseball.Contracts.Player.V1.PlayerStatus.Retired, DomainEnums.PlayerStatus.Retired)]
    [TestCase(Baseball.Contracts.Player.V1.PlayerStatus.Deceased, DomainEnums.PlayerStatus.Deceased)]
    public void PlayerStatus_ShouldMapCorrectly(Baseball.Contracts.Player.V1.PlayerStatus proto, DomainEnums.PlayerStatus expected)
    {
        Assert.That(proto.ToDomain(), Is.EqualTo(expected));
        Assert.That(expected.ToProto(), Is.EqualTo(proto));
    }

    [Test]
    [TestCase(Baseball.Contracts.Player.V1.PlayerExternalIdSource.MlbStatsApi, DomainEnums.PlayerExternalIdSource.MlbStatsApi)]
    [TestCase(Baseball.Contracts.Player.V1.PlayerExternalIdSource.Retrosheet, DomainEnums.PlayerExternalIdSource.Retrosheet)]
    public void PlayerExternalIdSource_ShouldMapCorrectly(Baseball.Contracts.Player.V1.PlayerExternalIdSource proto, DomainEnums.PlayerExternalIdSource expected)
    {
        Assert.That(proto.ToDomain(), Is.EqualTo(expected));
        Assert.That(expected.ToProto(), Is.EqualTo(proto));
    }
}
