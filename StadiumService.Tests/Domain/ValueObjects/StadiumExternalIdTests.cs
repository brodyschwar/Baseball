using StadiumService.Domain;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumServiceTests.Domain.ValueObjects;

[TestFixture]
public class StadiumExternalIdTests
{
    [Test]
    public void TestConstructor_WhenValid_Succeeds()
    {
        var id = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
        Assert.That(id.Source, Is.EqualTo(StadiumExternalIdSource.MlbStatsApi));
        Assert.That(id.Value, Is.EqualTo("31"));
    }

    [Test]
    public void TestConstructor_WhenValueIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, ""));
    }

    [Test]
    public void TestConstructor_WhenValueIsWhitespace_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "   "));
    }

    [Test]
    public void TestConstructor_WhenValueExceedsMaxLength_ThrowsDomainException()
    {
        var longValue = new string('x', StadiumExternalId.MaxLength + 1);
        Assert.Throws<DomainException>(() =>
            new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, longValue));
    }

    [Test]
    public void TestConstructor_TrimsValue()
    {
        var id = new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "  BOS07  ");
        Assert.That(id.Value, Is.EqualTo("BOS07"));
    }

    [Test]
    public void TestEquality_WhenSourceAndValueMatch_ReturnsTrue()
    {
        var id1 = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
        var id2 = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
        Assert.That(id1, Is.EqualTo(id2));
    }

    [Test]
    public void TestEquality_WhenSourceDiffers_ReturnsFalse()
    {
        var id1 = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
        var id2 = new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "31");
        Assert.That(id1, Is.Not.EqualTo(id2));
    }
}
