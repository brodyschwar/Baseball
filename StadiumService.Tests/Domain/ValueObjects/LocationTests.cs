using StadiumService.Domain;
using StadiumService.Domain.ValueObjects;

namespace StadiumServiceTests.Domain.ValueObjects;

[TestFixture]
public class LocationTests
{
    [Test]
    public void WithState_WhenRequiredFieldsProvided_Succeeds()
    {
        var location = Location.WithState("Denver", "CO", "USA");
        Assert.That(location.City, Is.EqualTo("Denver"));
        Assert.That(location.Country, Is.EqualTo("USA"));
        Assert.That(location.State, Is.EqualTo("CO"));
    }

    [Test]
    public void WithoutState_StateIsNull()
    {
        var location = Location.WithoutState("Tokyo", "Japan");
        Assert.That(location.City, Is.EqualTo("Tokyo"));
        Assert.That(location.Country, Is.EqualTo("Japan"));
        Assert.That(location.State, Is.Null);
    }

    [Test]
    public void WithoutState_WhenCityIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Location.WithoutState("", "USA"));
    }

    [Test]
    public void WithoutState_WhenCityIsWhitespace_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Location.WithoutState("   ", "USA"));
    }

    [Test]
    public void WithoutState_WhenCountryIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Location.WithoutState("Denver", ""));
    }

    [Test]
    public void WithState_WhenStateIsWhitespace_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Location.WithState("Denver", "   ", "USA"));
    }

    [Test]
    public void WithState_TrimsWhitespace()
    {
        var location = Location.WithState("  Boston  ", "  MA  ", "  USA  ");
        Assert.That(location.City, Is.EqualTo("Boston"));
        Assert.That(location.Country, Is.EqualTo("USA"));
        Assert.That(location.State, Is.EqualTo("MA"));
    }

    [Test]
    public void TestEquality_WhenAllFieldsMatch_ReturnsTrue()
    {
        var l1 = Location.WithState("Denver", "CO", "USA");
        var l2 = Location.WithState("Denver", "CO", "USA");
        Assert.That(l1, Is.EqualTo(l2));
    }

    [Test]
    public void TestEquality_WhenStateDiffers_ReturnsFalse()
    {
        var l1 = Location.WithState("Denver", "CO", "USA");
        var l2 = Location.WithState("Denver", "CA", "USA");
        Assert.That(l1, Is.Not.EqualTo(l2));
    }
}
