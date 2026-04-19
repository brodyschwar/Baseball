using Baseball.Contracts.Stadium.V1;
using StadiumService.Presentation.GRPC.Stadium.Validators;

namespace StadiumServiceTests.Presentation.Validators;

[TestFixture]
public class ProtoDateValidationTests
{
    private static RegisterStadiumRequest MakeRegisterRequest(Date openedOn) =>
        new()
        {
            Name = "Test Stadium",
            Location = new Location { City = "Denver", Country = "USA" },
            OpenedOn = openedOn,
            Orientation = StadiumOrientation.N,
            Elevation = 100,
            AttributePeriods =
            {
                new RegisterStadiumAttributePeriodInput
                {
                    EffectiveFrom = openedOn,
                    PlayingSurface = PlayingSurfaceType.NaturalGrass,
                    Type = StadiumType.OpenAir
                }
            }
        };

    [Test]
    public void RegisterStadiumRequest_WithMonthOutOfRange_FailsValidation()
    {
        var validator = new RegisterStadiumRequestValidator();
        var result = validator.Validate(MakeRegisterRequest(new Date { Year = 2023, Month = 13, Day = 1 }));

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("valid calendar date")), Is.True);
    }

    [Test]
    public void RegisterStadiumRequest_WithZeroMonth_FailsValidation()
    {
        var validator = new RegisterStadiumRequestValidator();
        var result = validator.Validate(MakeRegisterRequest(new Date { Year = 2023, Month = 0, Day = 1 }));

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Any(e => e.ErrorMessage.Contains("valid calendar date")), Is.True);
    }

    [Test]
    public void RegisterStadiumRequest_WithValidDate_PassesCalendarDateValidation()
    {
        var validator = new RegisterStadiumRequestValidator();
        var result = validator.Validate(MakeRegisterRequest(new Date { Year = 2023, Month = 6, Day = 15 }));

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
