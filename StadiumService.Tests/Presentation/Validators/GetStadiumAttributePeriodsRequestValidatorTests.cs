using Baseball.Contracts.Stadium.V1;
using StadiumService.Presentation.GRPC.Stadium.Validators;

namespace StadiumServiceTests.Presentation.Validators;

[TestFixture]
public class GetStadiumAttributePeriodsRequestValidatorTests
{
    private GetStadiumAttributePeriodsRequestValidator _validator = null!;

    [SetUp]
    public void SetUp() => _validator = new GetStadiumAttributePeriodsRequestValidator();

    [Test]
    public void StadiumId_WhenMissing_FailsValidation()
    {
        var request = new GetStadiumAttributePeriodsRequest();
        var result  = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "StadiumId"), Is.True);
    }

    [Test]
    public void StadiumId_WhenNotAGuid_FailsValidation()
    {
        var request = new GetStadiumAttributePeriodsRequest { StadiumId = "not-a-guid" };
        var result  = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "StadiumId"), Is.True);
    }

    [Test]
    public void StadiumId_WhenValidGuid_PassesValidation()
    {
        var request = new GetStadiumAttributePeriodsRequest { StadiumId = Guid.NewGuid().ToString() };
        var result  = _validator.Validate(request);
        Assert.That(result.IsValid, Is.True);
    }
}
