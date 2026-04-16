using Baseball.Contracts.Team.V1;
using TeamService.Presentation.GRPC.Team.Validators;

namespace TeamServiceTests.Presentation.GRPC.Team.GetTeamSummariesByIds;

[TestFixture]
public class GetTeamSummariesByIdsRequestValidatorTests
{
    private GetTeamSummariesByIdsRequestValidator _validator = null!;

    [SetUp]
    public void SetUp() => _validator = new GetTeamSummariesByIdsRequestValidator();

    [Test]
    public void Validate_ValidRequest_Passes()
    {
        var request = new GetTeamSummariesByIdsRequest();
        request.TeamIds.Add(Guid.NewGuid().ToString());
        request.TeamIds.Add(Guid.NewGuid().ToString());

        var result = _validator.Validate(request);

        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Validate_EmptyTeamIds_Fails()
    {
        var request = new GetTeamSummariesByIdsRequest();

        var result = _validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Single().ErrorMessage,
            Is.EqualTo("team_ids must contain at least one id."));
    }

    [Test]
    public void Validate_InvalidGuidInList_Fails()
    {
        var request = new GetTeamSummariesByIdsRequest();
        request.TeamIds.Add(Guid.NewGuid().ToString());
        request.TeamIds.Add("not-a-guid");

        var result = _validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors.Single().ErrorMessage,
            Is.EqualTo("Each team_id must be a valid GUID."));
    }

    [Test]
    public void Validate_AllInvalidGuids_ReportsErrorPerEntry()
    {
        var request = new GetTeamSummariesByIdsRequest();
        request.TeamIds.Add("bad1");
        request.TeamIds.Add("bad2");

        var result = _validator.Validate(request);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Count.EqualTo(2));
    }
}
