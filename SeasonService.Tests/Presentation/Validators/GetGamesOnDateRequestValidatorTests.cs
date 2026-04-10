using Baseball.Contracts.Season.V1;
using FluentValidation.TestHelper;
using Google.Protobuf.WellKnownTypes;
using SeasonService.Presentation.GRPC.Season.Validators;

namespace SeasonServiceTests.Presentation.Validators;

[TestFixture]
public class GetGamesOnDateRequestValidatorTests
{
    private GetGamesOnDateRequestValidator _validator = null!;

    [SetUp]
    public void SetUp() => _validator = new GetGamesOnDateRequestValidator();

    [Test]
    public void TestValidate_WhenDateIsNull_FailsValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = null
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(r => r.Date);
    }

    [Test]
    public void TestValidate_WhenDateIsCalendarImpossible_FailsValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = new Date { Year = 2024, Month = 2, Day = 30 }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(r => r.Date);
    }

    [Test]
    public void TestValidate_WhenApril31_FailsValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = new Date { Year = 2024, Month = 4, Day = 31 }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(r => r.Date);
    }

    [Test]
    public void TestValidate_WhenYearIsZero_FailsValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = new Date { Year = 0, Month = 1, Day = 1 }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(r => r.Date);
    }

    [Test]
    public void TestValidate_WhenMonthIsZero_FailsValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = new Date { Year = 2024, Month = 0, Day = 1 }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(r => r.Date);
    }

    [Test]
    public void TestValidate_WhenMonthIs13_FailsValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = new Date { Year = 2024, Month = 13, Day = 1 }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(r => r.Date);
    }

    [Test]
    public void TestValidate_WhenDayIs32_FailsValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = new Date { Year = 2024, Month = 1, Day = 32 }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(r => r.Date);
    }

    [Test]
    public void TestValidate_WhenDateIsValidLeapDay_PassesValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = new Date { Year = 2024, Month = 2, Day = 29 }
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveValidationErrorFor(r => r.Date);
    }

    [Test]
    public void TestValidate_WhenRequestIsValid_PassesValidation()
    {
        var request = new GetGamesOnDateRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            Date = new Date { Year = 2024, Month = 4, Day = 15 }
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
