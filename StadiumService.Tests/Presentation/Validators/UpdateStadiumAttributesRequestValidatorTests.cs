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

    // --- At-least-one-field-required ---

    [Test]
    public void NoFieldsProvided_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId };

        var result = _validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.True);
    }

    [Test]
    public void OnlyNameProvided_PassesAtLeastOneCheck()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId, Name = "New Name" };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.False);
    }

    [Test]
    public void OnlyPlayingSurfaceProvided_PassesAtLeastOneCheck()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            PlayingSurface = PlayingSurfaceType.ArtificialTurf
        };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.False);
    }

    [Test]
    public void OnlyCapacityProvided_PassesAtLeastOneCheck()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId, Capacity = 40000 };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.False);
    }

    [Test]
    public void OnlyClearCapacityTrue_PassesAtLeastOneCheck()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId, ClearCapacity = true };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.False);
    }

    [Test]
    public void OnlyDimensionsProvided_PassesAtLeastOneCheck()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 330 }
        };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.False);
    }

    [Test]
    public void OnlyClearDimensionsTrue_PassesAtLeastOneCheck()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId, ClearDimensions = true };

        var result = _validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.False);
    }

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
