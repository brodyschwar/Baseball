using Baseball.Contracts.Stadium.V1;
using StadiumService.Presentation.GRPC.Stadium.Validators;

namespace StadiumServiceTests.Presentation.Validators;

[TestFixture]
public class UpdateStadiumAttributesRequestValidatorTests
{
    private UpdateStadiumAttributesRequestValidator _validator = null!;
    private static string ValidStadiumId => Guid.NewGuid().ToString();

    [SetUp]
    public void SetUp() => _validator = new UpdateStadiumAttributesRequestValidator();

    // --- LeftCenter ---

    [Test]
    public void Dimensions_WithNegativeLeftCenter_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 330, LeftCenter = -1 }
        };

        var result = _validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("left_center")), Is.True);
    }

    [Test]
    public void Dimensions_WithZeroLeftCenter_PassesValidation()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 330, LeftCenter = 0 }
        };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("left_center")), Is.False);
    }

    [Test]
    public void Dimensions_WithPositiveLeftCenter_PassesValidation()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 330, LeftCenter = 370 }
        };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("left_center")), Is.False);
    }

    // --- RightCenter ---

    [Test]
    public void Dimensions_WithNegativeRightCenter_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 330, RightCenter = -1 }
        };

        var result = _validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("right_center")), Is.True);
    }

    [Test]
    public void Dimensions_WithZeroRightCenter_PassesValidation()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 330, RightCenter = 0 }
        };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("right_center")), Is.False);
    }

    [Test]
    public void Dimensions_WithPositiveRightCenter_PassesValidation()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 330, RightCenter = 370 }
        };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("right_center")), Is.False);
    }
}
