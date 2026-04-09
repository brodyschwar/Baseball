using Baseball.Contracts.Stadium.V1;
using StadiumService.Presentation.GRPC.Stadium.Validators;

namespace StadiumServiceTests.Presentation.Validators;

[TestFixture]
public class ProtoDateValidationTests
{
    [Test]
    public void RegisterStadiumRequest_WithMonthOutOfRange_FailsValidation()
    {
        var validator = new RegisterStadiumRequestValidator();
        var request = new RegisterStadiumRequest
        {
            Name = "Test Stadium",
            Location = new Location { City = "Denver", Country = "USA" },
            OpenedOn = new Date { Year = 2023, Month = 13, Day = 1 },
            Type = StadiumType.OpenAir,
            Orientation = StadiumOrientation.N,
            PlayingSurface = PlayingSurfaceType.NaturalGrass,
            Elevation = 100
        };

        var result = validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("valid calendar date")), Is.True);
    }

    [Test]
    public void RegisterStadiumRequest_WithZeroMonth_FailsValidation()
    {
        var validator = new RegisterStadiumRequestValidator();
        var request = new RegisterStadiumRequest
        {
            Name = "Test Stadium",
            Location = new Location { City = "Denver", Country = "USA" },
            OpenedOn = new Date { Year = 2023, Month = 0, Day = 1 },
            Type = StadiumType.OpenAir,
            Orientation = StadiumOrientation.N,
            PlayingSurface = PlayingSurfaceType.NaturalGrass,
            Elevation = 100
        };

        var result = validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("valid calendar date")), Is.True);
    }

    [Test]
    public void RegisterStadiumRequest_WithValidDate_PassesCalendarDateValidation()
    {
        var validator = new RegisterStadiumRequestValidator();
        var request = new RegisterStadiumRequest
        {
            Name = "Test Stadium",
            Location = new Location { City = "Denver", Country = "USA" },
            OpenedOn = new Date { Year = 2023, Month = 6, Day = 15 },
            Type = StadiumType.OpenAir,
            Orientation = StadiumOrientation.N,
            PlayingSurface = PlayingSurfaceType.NaturalGrass,
            Elevation = 100
        };

        var result = validator.Validate(request);

        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("valid calendar date")), Is.False);
    }

    [Test]
    public void CloseStadiumRequest_WithMonthOutOfRange_FailsValidation()
    {
        var validator = new CloseStadiumRequestValidator();
        var request = new CloseStadiumRequest
        {
            StadiumId = Guid.NewGuid().ToString(),
            ClosedOn = new Date { Year = 2024, Month = 13, Day = 1 }
        };

        var result = validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("valid calendar date")), Is.True);
    }

    [Test]
    public void GetStadiumAttributesOnRequest_WithNonExistentDate_FailsValidation()
    {
        var validator = new GetStadiumAttributesOnRequestValidator();
        var request = new GetStadiumAttributesOnRequest
        {
            StadiumId = Guid.NewGuid().ToString(),
            Date = new Date { Year = 2023, Month = 2, Day = 30 }
        };

        var result = validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("valid calendar date")), Is.True);
    }
}
