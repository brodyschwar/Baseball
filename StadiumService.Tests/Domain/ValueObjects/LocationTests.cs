using StadiumService.Domain;
using StadiumService.Domain.ValueObjects;

namespace StadiumServiceTests.Domain.ValueObjects;

[TestFixture]
public class LocationTests
{
    [Test]
    public void TestConstructor_WhenRequiredFieldsProvided_Succeeds()
    {
        var location = new Location("Denver", "USA", "CO");
        Assert.That(location.City, Is.EqualTo("Denver"));
        Assert.That(location.Country, Is.EqualTo("USA"));
        Assert.That(location.State, Is.EqualTo("CO"));
    }

    [Test]
    public void TestConstructor_WhenStateOmitted_StateIsNull()
    {
        var location = new Location("Tokyo", "Japan");
        Assert.That(location.City, Is.EqualTo("Tokyo"));
        Assert.That(location.Country, Is.EqualTo("Japan"));
        Assert.That(location.State, Is.Null);
    }

    [Test]
    public void TestConstructor_WhenCityIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Location("", "USA"));
    }

    [Test]
    public void TestConstructor_WhenCityIsWhitespace_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Location("   ", "USA"));
    }

    [Test]
    public void TestConstructor_WhenCountryIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Location("Denver", ""));
    }

    [Test]
    public void TestConstructor_TrimsWhitespace()
    {
        var location = new Location("  Boston  ", "  USA  ", "  MA  ");
        Assert.That(location.City, Is.EqualTo("Boston"));
        Assert.That(location.Country, Is.EqualTo("USA"));
        Assert.That(location.State, Is.EqualTo("MA"));
    }

    [Test]
    public void TestEquality_WhenAllFieldsMatch_ReturnsTrue()
    {
        var l1 = new Location("Denver", "USA", "CO");
        var l2 = new Location("Denver", "USA", "CO");
        Assert.That(l1, Is.EqualTo(l2));
    }

    [Test]
    public void TestEquality_WhenStateDiffers_ReturnsFalse()
    {
        var l1 = new Location("Denver", "USA", "CO");
        var l2 = new Location("Denver", "USA", "CA");
        Assert.That(l1, Is.Not.EqualTo(l2));
    }
}
