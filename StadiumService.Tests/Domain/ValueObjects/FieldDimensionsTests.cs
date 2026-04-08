using StadiumService.Domain;
using StadiumService.Domain.ValueObjects;

namespace StadiumServiceTests.Domain.ValueObjects;

[TestFixture]
public class FieldDimensionsTests
{
    [Test]
    public void TestConstructor_WhenRequiredFieldsValid_Succeeds()
    {
        var dims = new FieldDimensions(leftField: 330, center: 400, rightField: 330);
        Assert.That(dims.LeftField, Is.EqualTo(330));
        Assert.That(dims.Center, Is.EqualTo(400));
        Assert.That(dims.RightField, Is.EqualTo(330));
        Assert.That(dims.LeftCenter, Is.Null);
        Assert.That(dims.RightCenter, Is.Null);
    }

    [Test]
    public void TestConstructor_WhenAllFieldsProvided_Succeeds()
    {
        var dims = new FieldDimensions(347, 415, 350, leftCenter: 390, rightCenter: 375);
        Assert.That(dims.LeftCenter, Is.EqualTo(390));
        Assert.That(dims.RightCenter, Is.EqualTo(375));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void TestConstructor_WhenLeftFieldNotPositive_ThrowsDomainException(int value)
    {
        Assert.Throws<DomainException>(() => new FieldDimensions(value, 400, 330));
    }

    [TestCase(0)]
    [TestCase(-5)]
    public void TestConstructor_WhenCenterNotPositive_ThrowsDomainException(int value)
    {
        Assert.Throws<DomainException>(() => new FieldDimensions(330, value, 330));
    }

    [TestCase(0)]
    [TestCase(-10)]
    public void TestConstructor_WhenRightFieldNotPositive_ThrowsDomainException(int value)
    {
        Assert.Throws<DomainException>(() => new FieldDimensions(330, 400, value));
    }

    [Test]
    public void TestConstructor_WhenLeftCenterIsZero_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new FieldDimensions(330, 400, 330, leftCenter: 0));
    }

    [Test]
    public void TestConstructor_WhenRightCenterIsNegative_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new FieldDimensions(330, 400, 330, rightCenter: -5));
    }

    [Test]
    public void TestEquality_WhenAllFieldsMatch_ReturnsTrue()
    {
        var d1 = new FieldDimensions(330, 400, 330, 370, 370);
        var d2 = new FieldDimensions(330, 400, 330, 370, 370);
        Assert.That(d1, Is.EqualTo(d2));
    }

    [Test]
    public void TestEquality_WhenCenterDiffers_ReturnsFalse()
    {
        var d1 = new FieldDimensions(330, 400, 330);
        var d2 = new FieldDimensions(330, 410, 330);
        Assert.That(d1, Is.Not.EqualTo(d2));
    }
}
