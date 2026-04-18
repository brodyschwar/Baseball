using StadiumService.Domain;
using StadiumService.Domain.Enums;
using StadiumService.Domain.Stadium;
using StadiumService.Domain.ValueObjects;

namespace StadiumServiceTests.Domain.StadiumAggregate;

[TestFixture]
public class StadiumAttributesPeriodTests
{
    private static StadiumAttributesPeriodId NewId() => StadiumAttributesPeriodId.New();

    private static StadiumAttributesPeriod MakeOpen(
        DateOnly? from = null,
        PlayingSurfaceType surface = PlayingSurfaceType.NaturalGrass,
        RoofType roofType          = RoofType.OpenAir,
        int? capacity              = 37755,
        FieldDimensions? dims      = null) =>
        new(NewId(), surface, roofType, capacity, dims,
            effectiveFrom: from ?? new DateOnly(1912, 4, 20),
            effectiveTo:   null);

    private static StadiumAttributesPeriod MakeClosed(
        DateOnly from, DateOnly to,
        PlayingSurfaceType surface = PlayingSurfaceType.NaturalGrass,
        RoofType roofType          = RoofType.OpenAir) =>
        new(NewId(), surface, roofType, capacity: null, dimensions: null,
            effectiveFrom: from,
            effectiveTo:   to);

    // ── Constructor ───────────────────────────────────────────────────────────

    [Test]
    public void TestConstructor_WhenValidInput_SetsProperties()
    {
        var id    = NewId();
        var from  = new DateOnly(1912, 4, 20);
        var to    = new DateOnly(1970, 4, 1);
        var dims  = new FieldDimensions(310, 420, 302);

        var period = new StadiumAttributesPeriod(
            id, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir,
            capacity: 37755, dimensions: dims,
            effectiveFrom: from, effectiveTo: to);

        Assert.Multiple(() =>
        {
            Assert.That(period.Id,             Is.EqualTo(id));
            Assert.That(period.PlayingSurface,  Is.EqualTo(PlayingSurfaceType.NaturalGrass));
            Assert.That(period.RoofType,        Is.EqualTo(RoofType.OpenAir));
            Assert.That(period.Capacity,        Is.EqualTo(37755));
            Assert.That(period.Dimensions,      Is.EqualTo(dims));
            Assert.That(period.EffectiveFrom,   Is.EqualTo(from));
            Assert.That(period.EffectiveTo,     Is.EqualTo(to));
            Assert.That(period.IsOpen,          Is.False);
        });
    }

    [Test]
    public void TestConstructor_WhenNullableFieldsAreNull_SetsNullProperties()
    {
        var period = new StadiumAttributesPeriod(
            NewId(), PlayingSurfaceType.NaturalGrass, RoofType.OpenAir,
            capacity: null, dimensions: null,
            effectiveFrom: new DateOnly(1880, 5, 1),
            effectiveTo:   null);

        Assert.Multiple(() =>
        {
            Assert.That(period.Capacity,   Is.Null);
            Assert.That(period.Dimensions, Is.Null);
            Assert.That(period.IsOpen,     Is.True);
        });
    }

    [Test]
    public void TestConstructor_WhenEffectiveToEqualsEffectiveFrom_DoesNotThrow()
    {
        var date = new DateOnly(2000, 1, 1);
        Assert.DoesNotThrow(() => MakeClosed(date, date));
    }

    [Test]
    public void TestConstructor_WhenEffectiveToIsBeforeEffectiveFrom_ThrowsDomainException()
    {
        var from = new DateOnly(2000, 1, 1);
        var to   = new DateOnly(1999, 12, 31);
        Assert.Throws<DomainException>(() => MakeClosed(from, to));
    }

    // ── IsOpen ────────────────────────────────────────────────────────────────

    [Test]
    public void TestIsOpen_WhenEffectiveToIsNull_ReturnsTrue()
    {
        var period = MakeOpen();
        Assert.That(period.IsOpen, Is.True);
    }

    [Test]
    public void TestIsOpen_WhenEffectiveToIsSet_ReturnsFalse()
    {
        var period = MakeClosed(new DateOnly(1912, 4, 20), new DateOnly(1970, 4, 1));
        Assert.That(period.IsOpen, Is.False);
    }

    // ── Contains ──────────────────────────────────────────────────────────────

    [Test]
    public void TestContains_WhenDateIsOnEffectiveFrom_ReturnsTrue()
    {
        var from = new DateOnly(1912, 4, 20);
        var period = MakeOpen(from: from);
        Assert.That(period.Contains(from), Is.True);
    }

    [Test]
    public void TestContains_WhenDateIsWithinBounds_ReturnsTrue()
    {
        var period = MakeClosed(new DateOnly(1912, 4, 20), new DateOnly(1970, 4, 1));
        Assert.That(period.Contains(new DateOnly(1960, 7, 4)), Is.True);
    }

    [Test]
    public void TestContains_WhenDateIsExactlyEffectiveTo_ReturnsFalse()
    {
        var to     = new DateOnly(1970, 4, 1);
        var period = MakeClosed(new DateOnly(1912, 4, 20), to);
        Assert.That(period.Contains(to), Is.False);
    }

    [Test]
    public void TestContains_WhenDateIsAfterEffectiveTo_ReturnsFalse()
    {
        var period = MakeClosed(new DateOnly(1912, 4, 20), new DateOnly(1970, 4, 1));
        Assert.That(period.Contains(new DateOnly(1971, 1, 1)), Is.False);
    }

    [Test]
    public void TestContains_WhenDateIsBeforeEffectiveFrom_ReturnsFalse()
    {
        var period = MakeOpen(from: new DateOnly(1912, 4, 20));
        Assert.That(period.Contains(new DateOnly(1911, 1, 1)), Is.False);
    }

    [Test]
    public void TestContains_WhenOpenPeriodAndDateIsAfterEffectiveFrom_ReturnsTrue()
    {
        var period = MakeOpen(from: new DateOnly(1912, 4, 20));
        Assert.That(period.Contains(new DateOnly(2025, 1, 1)), Is.True);
    }

    // ── Close ─────────────────────────────────────────────────────────────────

    [Test]
    public void TestClose_WhenDateIsAfterEffectiveFrom_SetsEffectiveToAndClosesInterval()
    {
        var period    = MakeOpen(from: new DateOnly(1912, 4, 20));
        var closeDate = new DateOnly(1970, 4, 1);

        period.Close(closeDate);

        Assert.That(period.EffectiveTo, Is.EqualTo(closeDate));
        Assert.That(period.IsOpen,       Is.False);
    }

    [Test]
    public void TestClose_WhenDateIsOnEffectiveFrom_DoesNotThrow()
    {
        var from   = new DateOnly(1912, 4, 20);
        var period = MakeOpen(from: from);
        Assert.DoesNotThrow(() => period.Close(from));
    }

    [Test]
    public void TestClose_WhenDateIsBeforeEffectiveFrom_ThrowsDomainException()
    {
        var period = MakeOpen(from: new DateOnly(1912, 4, 20));
        Assert.Throws<DomainException>(() => period.Close(new DateOnly(1911, 1, 1)));
    }

    // ── SetEffectiveTo ────────────────────────────────────────────────────────

    [Test]
    public void TestSetEffectiveTo_WhenDateIsValid_SetsValue()
    {
        var period  = MakeOpen(from: new DateOnly(1912, 4, 20));
        var newDate = new DateOnly(1980, 6, 15);

        period.SetEffectiveTo(newDate);

        Assert.That(period.EffectiveTo, Is.EqualTo(newDate));
        Assert.That(period.IsOpen,       Is.False);
    }

    [Test]
    public void TestSetEffectiveTo_WhenNull_ReOpensInterval()
    {
        var period = MakeClosed(new DateOnly(1912, 4, 20), new DateOnly(1970, 4, 1));

        period.SetEffectiveTo(null);

        Assert.That(period.EffectiveTo, Is.Null);
        Assert.That(period.IsOpen,       Is.True);
    }

    [Test]
    public void TestSetEffectiveTo_WhenDateEqualsEffectiveFrom_DoesNotThrow()
    {
        var from   = new DateOnly(1970, 4, 1);
        var period = MakeOpen(from: from);
        Assert.DoesNotThrow(() => period.SetEffectiveTo(from));
    }

    [Test]
    public void TestSetEffectiveTo_WhenDateIsBeforeEffectiveFrom_ThrowsDomainException()
    {
        var period = MakeOpen(from: new DateOnly(1912, 4, 20));
        Assert.Throws<DomainException>(() => period.SetEffectiveTo(new DateOnly(1911, 1, 1)));
    }
}
