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

    // ── stadium_id ────────────────────────────────────────────────────────────

    [Test]
    public void StadiumId_WhenMissing_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest { Name = "New Name" };
        var result  = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "StadiumId"), Is.True);
    }

    [Test]
    public void StadiumId_WhenNotAGuid_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = "not-a-guid", Name = "New Name" };
        var result  = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.PropertyName == "StadiumId"), Is.True);
    }

    [Test]
    public void StadiumId_WhenValidGuid_PassesStadiumIdRule()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId, Name = "New Name" };
        var result  = _validator.Validate(request);
        Assert.That(result.Errors.Any(e => e.PropertyName == "StadiumId"), Is.False);
    }

    // ── at-least-one attribute ────────────────────────────────────────────────

    [Test]
    public void NoFieldsProvided_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId };
        var result  = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.True);
    }

    [Test]
    public void NameProvided_PassesAtLeastOneCheck()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId, Name = "New Name" };
        var result  = _validator.Validate(request);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("at least one attribute")), Is.False);
    }

    // ── name ──────────────────────────────────────────────────────────────────

    [Test]
    public void Name_WhenEmptyString_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId, Name = "" };
        var result  = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("must not be empty")), Is.True);
    }

    [Test]
    public void Name_WhenWhitespaceOnly_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest { StadiumId = ValidStadiumId, Name = "   " };
        var result  = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("must not be empty")), Is.True);
    }

    [Test]
    public void Name_WhenExactly200Chars_PassesValidation()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Name      = new string('A', 200)
        };
        var result = _validator.Validate(request);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("200 characters")), Is.False);
    }

    [Test]
    public void Name_WhenOver200Chars_FailsValidation()
    {
        var request = new UpdateStadiumAttributesRequest
        {
            StadiumId = ValidStadiumId,
            Name      = new string('A', 201)
        };
        var result = _validator.Validate(request);
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("200 characters")), Is.True);
    }
}
