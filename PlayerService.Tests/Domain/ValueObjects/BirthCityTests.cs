using PlayerService.Domain;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Domain.ValueObjects;

[TestFixture]
public class BirthCityTests
{
    [Test]
    public void TestConstructor_WhenValidInput_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => new BirthCity("Oshu", "Japan", "Iwate"));
    }

    [Test]
    public void TestConstructor_WhenCityIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new BirthCity("", "Japan"));
    }

    [Test]
    public void TestConstructor_WhenCountryIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new BirthCity("Oshu", ""));
    }

    [Test]
    public void TestConstructor_WhenComponentTooLong_ThrowsDomainException()
    {
        var longValue = new string('a', BirthCity.MaxLength + 1);
        Assert.Throws<DomainException>(() => new BirthCity(longValue, "Japan"));
    }

    [Test]
    public void TestRegion_WhenProvided_IsSet()
    {
        var birthCity = new BirthCity("Oshu", "Japan", "Iwate");
        Assert.That(birthCity.Region, Is.EqualTo("Iwate"));
    }

    [Test]
    public void TestRegion_WhenNotProvided_IsNull()
    {
        var birthCity = new BirthCity("Oshu", "Japan");
        Assert.That(birthCity.Region, Is.Null);
    }
}
