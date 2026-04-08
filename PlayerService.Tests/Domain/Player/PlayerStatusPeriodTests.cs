using PlayerService.Domain;
using PlayerService.Domain.Enums;
using PlayerService.Domain.Player;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Domain.Player;

[TestFixture]
public class PlayerStatusPeriodTests
{
    [Test]
    public void TestConstructor_WhenValidInput_SetsProperties()
    {
        var id = PlayerStatusPeriodId.New();
        var from = new DateOnly(2023, 1, 1);
        var to = new DateOnly(2023, 12, 31);
        var period = new PlayerStatusPeriod(id, PlayerStatus.Active, from, to);

        Assert.That(period.Id, Is.EqualTo(id));
        Assert.That(period.Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(period.EffectiveFrom, Is.EqualTo(from));
        Assert.That(period.EffectiveTo, Is.EqualTo(to));
        Assert.That(period.IsOpen, Is.False);
    }

    [Test]
    public void TestConstructor_WhenEffectiveToIsBeforeEffectiveFrom_ThrowsDomainException()
    {
        var from = new DateOnly(2023, 1, 1);
        var to = new DateOnly(2022, 1, 1);
        Assert.Throws<DomainException>(() => new PlayerStatusPeriod(PlayerStatusPeriodId.New(), PlayerStatus.Active, from, to));
    }

    [Test]
    public void TestIsOpen_WhenEffectiveToIsNull_ReturnsTrue()
    {
        var period = new PlayerStatusPeriod(PlayerStatusPeriodId.New(), PlayerStatus.Active, new DateOnly(2023, 1, 1), null);
        Assert.That(period.IsOpen, Is.True);
    }

    [Test]
    public void TestContains_WhenDateIsWithinRange_ReturnsTrue()
    {
        var period = new PlayerStatusPeriod(PlayerStatusPeriodId.New(), PlayerStatus.Active, new DateOnly(2023, 1, 1), new DateOnly(2023, 1, 10));
        Assert.That(period.Contains(new DateOnly(2023, 1, 1)), Is.True);
        Assert.That(period.Contains(new DateOnly(2023, 1, 5)), Is.True);
        Assert.That(period.Contains(new DateOnly(2023, 1, 9)), Is.True);
    }

    [Test]
    public void TestContains_WhenDateIsExactlyEffectiveTo_ReturnsFalse()
    {
        var period = new PlayerStatusPeriod(PlayerStatusPeriodId.New(), PlayerStatus.Active, new DateOnly(2023, 1, 1), new DateOnly(2023, 1, 10));
        Assert.That(period.Contains(new DateOnly(2023, 1, 10)), Is.False);
    }

    [Test]
    public void TestContains_WhenOpenPeriodAndDateIsAfterEffectiveFrom_ReturnsTrue()
    {
        var period = new PlayerStatusPeriod(PlayerStatusPeriodId.New(), PlayerStatus.Active, new DateOnly(2023, 1, 1), null);
        Assert.That(period.Contains(new DateOnly(2025, 1, 1)), Is.True);
    }

    [Test]
    public void TestClose_WhenDateIsValid_SetsEffectiveTo()
    {
        var period = new PlayerStatusPeriod(PlayerStatusPeriodId.New(), PlayerStatus.Active, new DateOnly(2023, 1, 1), null);
        var closeDate = new DateOnly(2023, 1, 10);
        period.Close(closeDate);
        Assert.That(period.EffectiveTo, Is.EqualTo(closeDate));
        Assert.That(period.IsOpen, Is.False);
    }

    [Test]
    public void TestClose_WhenDateIsBeforeEffectiveFrom_ThrowsDomainException()
    {
        var period = new PlayerStatusPeriod(PlayerStatusPeriodId.New(), PlayerStatus.Active, new DateOnly(2023, 1, 1), null);
        Assert.Throws<DomainException>(() => period.Close(new DateOnly(2022, 1, 1)));
    }
}
