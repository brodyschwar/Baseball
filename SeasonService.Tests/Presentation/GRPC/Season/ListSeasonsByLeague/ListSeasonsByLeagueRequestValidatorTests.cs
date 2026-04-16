using Baseball.Contracts.Season.V1;
using FluentValidation.TestHelper;
using SeasonService.Presentation.GRPC.Season.Validators;

namespace SeasonServiceTests.Presentation.GRPC.Season.ListSeasonsByLeague;

[TestFixture]
public class ListSeasonsByLeagueRequestValidatorTests
{
    private ListSeasonsByLeagueRequestValidator _validator = null!;

    [SetUp]
    public void SetUp() => _validator = new ListSeasonsByLeagueRequestValidator();

    [Test]
    public void TestValidate_WhenLeagueIdIsEmpty_FailsValidation()
    {
        var request = new ListSeasonsByLeagueRequest { LeagueId = "" };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.LeagueId);
    }

    [Test]
    public void TestValidate_WhenLeagueIdIsNotAGuid_FailsValidation()
    {
        var request = new ListSeasonsByLeagueRequest { LeagueId = "not-a-guid" };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.LeagueId);
    }

    [Test]
    public void TestValidate_WhenLeagueIdIsValidGuid_PassesValidation()
    {
        var request = new ListSeasonsByLeagueRequest { LeagueId = Guid.NewGuid().ToString() };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
