using StadiumService.Domain.ValueObjects;

namespace StadiumServiceTests.Domain.ValueObjects;

[TestFixture]
public class StadiumAttributesPeriodIdTests
{
    [Test]
    public void TestNew_ReturnsNonEmptyGuid()
    {
        var id = StadiumAttributesPeriodId.New();
        Assert.That(id.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void TestNew_ReturnsDifferentValuesEachCall()
    {
        var id1 = StadiumAttributesPeriodId.New();
        var id2 = StadiumAttributesPeriodId.New();
        Assert.That(id1, Is.Not.EqualTo(id2));
    }

    [Test]
    public void TestFrom_ReturnsIdWithCorrectValue()
    {
        var guid = Guid.NewGuid();
        var id   = StadiumAttributesPeriodId.From(guid);
        Assert.That(id.Value, Is.EqualTo(guid));
    }

    [Test]
    public void TestEquality_WhenValuesAreEqual_ReturnsTrue()
    {
        var guid = Guid.NewGuid();
        var id1  = StadiumAttributesPeriodId.From(guid);
        var id2  = StadiumAttributesPeriodId.From(guid);
        Assert.That(id1, Is.EqualTo(id2));
        Assert.That(id1 == id2, Is.True);
    }

    [Test]
    public void TestEquality_WhenValuesAreDifferent_ReturnsFalse()
    {
        var id1 = StadiumAttributesPeriodId.New();
        var id2 = StadiumAttributesPeriodId.New();
        Assert.That(id1, Is.Not.EqualTo(id2));
    }
}
