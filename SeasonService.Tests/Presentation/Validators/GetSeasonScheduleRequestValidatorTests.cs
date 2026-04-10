using Baseball.Contracts.Season.V1;
using FluentValidation.TestHelper;
using SeasonService.Presentation.GRPC.Season.Validators;

namespace SeasonServiceTests.Presentation.Validators;

[TestFixture]
public class GetSeasonScheduleRequestValidatorTests
{
    private GetSeasonScheduleRequestValidator _validator = null!;

    [SetUp]
    public void SetUp() => _validator = new GetSeasonScheduleRequestValidator();

    [Test]
    public void TestValidate_WhenLeagueIdIsEmpty_FailsValidation()
    {
        var request = new GetSeasonScheduleRequest { LeagueId = "", Year = 2024 };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.LeagueId);
    }

    [Test]
    public void TestValidate_WhenLeagueIdIsNotGuid_FailsValidation()
    {
        var request = new GetSeasonScheduleRequest { LeagueId = "not-a-guid", Year = 2024 };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.LeagueId);
    }

    [Test]
    public void TestValidate_WhenYearIsZero_FailsValidation()
    {
        var request = new GetSeasonScheduleRequest { LeagueId = Guid.NewGuid().ToString(), Year = 0 };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.Year);
    }

    [Test]
    public void TestValidate_WhenGameTypeFilterIsUnknownValue_FailsValidation()
    {
        var request = new GetSeasonScheduleRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            GameTypeFilter = (GameType)999
        };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.GameTypeFilter);
    }

    [Test]
    public void TestValidate_WhenGameTypeFilterIsUnspecified_PassesValidation()
    {
        var request = new GetSeasonScheduleRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            GameTypeFilter = GameType.Unspecified
        };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveValidationErrorFor(r => r.GameTypeFilter);
    }

    [Test]
    public void TestValidate_WhenGameTypeFilterIsKnownValue_PassesValidation()
    {
        var request = new GetSeasonScheduleRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            GameTypeFilter = GameType.RegularSeason
        };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveValidationErrorFor(r => r.GameTypeFilter);
    }

    [Test]
    public void TestValidate_WhenRequestIsValid_PassesValidation()
    {
        var request = new GetSeasonScheduleRequest
        {
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            GameTypeFilter = GameType.RegularSeason
        };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
