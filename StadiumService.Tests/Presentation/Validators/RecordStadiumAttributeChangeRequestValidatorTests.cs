using Baseball.Contracts.Stadium.V1;
using StadiumService.Presentation.GRPC.Stadium.Validators;
using Google.Protobuf.WellKnownTypes;

namespace StadiumServiceTests.Presentation.Validators;

[TestFixture]
public class RecordStadiumAttributeChangeRequestValidatorTests
{
    private RecordStadiumAttributeChangeRequestValidator _validator = null!;
    private static string ValidStadiumId => Guid.NewGuid().ToString();
    private static Date   ValidDate      => new() { Year = 1970, Month = 4, Day = 1 };

    [SetUp]
    public void SetUp() => _validator = new RecordStadiumAttributeChangeRequestValidator();

    private RecordStadiumAttributeChangeRequest ValidRequest() => new()
    {
        StadiumId     = ValidStadiumId,
        EffectiveFrom = ValidDate,
        PlayingSurface = PlayingSurfaceType.ArtificialTurf,
        Type           = StadiumType.OpenAir,
    };

    // ── stadium_id ────────────────────────────────────────────────────────────

    [Test]
    public void StadiumId_WhenMissing_FailsValidation()
    {
        var request = ValidRequest();
        request.StadiumId = "";
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "StadiumId"), Is.True);
    }

    [Test]
    public void StadiumId_WhenNotAGuid_FailsValidation()
    {
        var request = ValidRequest();
        request.StadiumId = "not-a-guid";
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "StadiumId"), Is.True);
    }

    [Test]
    public void StadiumId_WhenValidGuid_PassesRule()
    {
        var result = _validator.Validate(ValidRequest());
        Assert.That(result.Errors.Any(e => e.PropertyName == "StadiumId"), Is.False);
    }

    // ── effective_from ────────────────────────────────────────────────────────

    [Test]
    public void EffectiveFrom_WhenMissing_FailsValidation()
    {
        var request = ValidRequest();
        request.EffectiveFrom = new Date(); // unset (all zeros)
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "EffectiveFrom"), Is.True);
    }

    [Test]
    public void EffectiveFrom_WhenInvalidCalendarDate_FailsValidation()
    {
        var request = ValidRequest();
        request.EffectiveFrom = new Date { Year = 2024, Month = 13, Day = 1 };
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "EffectiveFrom"), Is.True);
    }

    [Test]
    public void EffectiveFrom_WhenValid_PassesRule()
    {
        var result = _validator.Validate(ValidRequest());
        Assert.That(result.Errors.Any(e => e.PropertyName == "EffectiveFrom"), Is.False);
    }

    // ── playing_surface ───────────────────────────────────────────────────────

    [Test]
    public void PlayingSurface_WhenUnspecified_FailsValidation()
    {
        var request = ValidRequest();
        request.PlayingSurface = PlayingSurfaceType.Unspecified;
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "PlayingSurface"), Is.True);
    }

    [Test]
    public void PlayingSurface_WhenSpecified_PassesRule()
    {
        var result = _validator.Validate(ValidRequest());
        Assert.That(result.Errors.Any(e => e.PropertyName == "PlayingSurface"), Is.False);
    }

    // ── type (roof type) ──────────────────────────────────────────────────────

    [Test]
    public void Type_WhenUnspecified_FailsValidation()
    {
        var request = ValidRequest();
        request.Type = StadiumType.Unspecified;
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "Type"), Is.True);
    }

    [Test]
    public void Type_WhenSpecified_PassesRule()
    {
        var result = _validator.Validate(ValidRequest());
        Assert.That(result.Errors.Any(e => e.PropertyName == "Type"), Is.False);
    }

    // ── capacity ──────────────────────────────────────────────────────────────

    [Test]
    public void Capacity_WhenAbsent_PassesRule()
    {
        var request = ValidRequest();
        request.Capacity = null;
        var result = _validator.Validate(request);
        Assert.That(result.Errors.Any(e => e.PropertyName == "Capacity"), Is.False);
    }

    [Test]
    public void Capacity_WhenZero_FailsValidation()
    {
        var request = ValidRequest();
        request.Capacity = 0;
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "Capacity"), Is.True);
    }

    [Test]
    public void Capacity_WhenNegative_FailsValidation()
    {
        var request = ValidRequest();
        request.Capacity = -1;
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "Capacity"), Is.True);
    }

    [Test]
    public void Capacity_WhenPositive_PassesRule()
    {
        var request = ValidRequest();
        request.Capacity = 40000;
        var result = _validator.Validate(request);
        Assert.That(result.Errors.Any(e => e.PropertyName == "Capacity"), Is.False);
    }

    // ── dimensions ────────────────────────────────────────────────────────────

    [Test]
    public void Dimensions_WhenAbsent_PassesValidation()
    {
        var request = ValidRequest();
        request.Dimensions = null;
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Dimensions_WhenRequiredFieldsPositive_PassesValidation()
    {
        var request = ValidRequest();
        request.Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 330 };
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Dimensions_WhenLeftFieldZero_FailsValidation()
    {
        var request = ValidRequest();
        request.Dimensions = new FieldDimensions { LeftField = 0, Center = 400, RightField = 330 };
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("left_field")), Is.True);
    }

    [Test]
    public void Dimensions_WhenCenterZero_FailsValidation()
    {
        var request = ValidRequest();
        request.Dimensions = new FieldDimensions { LeftField = 330, Center = 0, RightField = 330 };
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("center")), Is.True);
    }

    [Test]
    public void Dimensions_WhenRightFieldZero_FailsValidation()
    {
        var request = ValidRequest();
        request.Dimensions = new FieldDimensions { LeftField = 330, Center = 400, RightField = 0 };
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("right_field")), Is.True);
    }

    [Test]
    public void Dimensions_WhenOptionalPowerAlleyIsNonZero_PassesValidation()
    {
        var request = ValidRequest();
        request.Dimensions = new FieldDimensions
        {
            LeftField = 330, Center = 400, RightField = 330,
            LeftCenter = 375, RightCenter = 375
        };
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.True);
    }
}
