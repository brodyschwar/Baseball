using PlayerService.Domain;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Domain.ValueObjects;

[TestFixture]
public class FullNameTests
{
    [Test]
    public void TestConstructor_WhenFirstAndLastProvided_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => new FullName("Shohei", "Ohtani"));
    }

    [Test]
    public void TestConstructor_WhenLastNameIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new FullName("Shohei", ""));
    }

    [Test]
    public void TestConstructor_WhenFirstNameIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new FullName("", "Ohtani"));
    }

    [Test]
    public void TestConstructor_WhenComponentTooLong_ThrowsDomainException()
    {
        var longName = new string('a', FullName.MaxComponentLength + 1);
        Assert.Throws<DomainException>(() => new FullName(longName, "Ohtani"));
    }

    [Test]
    public void TestDisplay_WhenAllComponentsProvided_ReturnsCorrectFormat()
    {
        var name = new FullName("Shohei", "Ohtani", "None", "Jr.");
        Assert.That(name.Display, Is.EqualTo("Shohei None Ohtani Jr."));
    }

    [Test]
    public void TestNormalized_WhenMixedCasingAndAccents_ReturnsCleanForm()
    {
        var name = new FullName("José", "Altuve");
        Assert.That(name.Normalized, Is.EqualTo("jose altuve"));
    }
}
