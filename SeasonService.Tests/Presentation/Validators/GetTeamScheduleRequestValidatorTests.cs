using Baseball.Contracts.Season.V1;
using FluentValidation.TestHelper;
using SeasonService.Presentation.GRPC.Season.Validators;

namespace SeasonServiceTests.Presentation.Validators;

[TestFixture]
public class GetTeamScheduleRequestValidatorTests
{
    private GetTeamScheduleRequestValidator _validator = null!;

    [SetUp]
    public void SetUp() => _validator = new GetTeamScheduleRequestValidator();

    [Test]
    public void TestValidate_WhenTeamIdIsEmpty_FailsValidation()
    {
        var request = new GetTeamScheduleRequest
        {
            TeamId = "",
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024
        };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.TeamId);
    }

    [Test]
    public void TestValidate_WhenLeagueIdIsEmpty_FailsValidation()
    {
        var request = new GetTeamScheduleRequest
        {
            TeamId = Guid.NewGuid().ToString(),
            LeagueId = "",
            Year = 2024
        };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.LeagueId);
    }

    [Test]
    public void TestValidate_WhenYearIsZero_FailsValidation()
    {
        var request = new GetTeamScheduleRequest
        {
            TeamId = Guid.NewGuid().ToString(),
            LeagueId = Guid.NewGuid().ToString(),
            Year = 0
        };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.Year);
    }

    [Test]
    public void TestValidate_WhenGameTypeFilterIsUnknownValue_FailsValidation()
    {
        var request = new GetTeamScheduleRequest
        {
            TeamId = Guid.NewGuid().ToString(),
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
        var request = new GetTeamScheduleRequest
        {
            TeamId = Guid.NewGuid().ToString(),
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
        var request = new GetTeamScheduleRequest
        {
            TeamId = Guid.NewGuid().ToString(),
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
        var request = new GetTeamScheduleRequest
        {
            TeamId = Guid.NewGuid().ToString(),
            LeagueId = Guid.NewGuid().ToString(),
            Year = 2024,
            GameTypeFilter = GameType.RegularSeason
        };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
