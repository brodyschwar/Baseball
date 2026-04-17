using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Application.Queries.GetImportScriptRun;
using ImportService.Tests.Builders;
using Moq;

namespace ImportService.Tests.Application.Queries;

[TestFixture]
public class GetImportScriptRunQueryHandlerTests
{
    private Mock<IImportScriptRunRepository> _runRepo;
    private GetImportScriptRunQueryHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _runRepo = new Mock<IImportScriptRunRepository>();
        _sut = new GetImportScriptRunQueryHandler(_runRepo.Object);
    }

    [Test]
    public async Task HandleAsync_WhenRunNotFound_ReturnsNotFoundError()
    {
        var run = ImportScriptRunBuilder.Pending();
        _runRepo.Setup(r => r.GetByIdAsync(run.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportErrors.ScriptRunNotFound(run.Id));

        var result = await _sut.HandleAsync(new GetImportScriptRunQuery(run.Id));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_WhenRunFound_ReturnsMappedDto()
    {
        var run = ImportScriptRunBuilder.Running();
        _runRepo.Setup(r => r.GetByIdAsync(run.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);

        var result = await _sut.HandleAsync(new GetImportScriptRunQuery(run.Id));

        Assert.That(result.IsError, Is.False);
        var dto = result.Value;
        Assert.Multiple(() =>
        {
            Assert.That(dto.Id, Is.EqualTo(run.Id.Value));
            Assert.That(dto.ScriptId, Is.EqualTo(run.ScriptId));
            Assert.That(dto.ScriptName, Is.EqualTo(run.ScriptName));
            Assert.That(dto.Status, Is.EqualTo(run.Status.ToString()));
            Assert.That(dto.ConflictMode, Is.EqualTo(run.ConflictMode.ToString()));
            Assert.That(dto.FailureMode, Is.EqualTo(run.FailureMode.ToString()));
            Assert.That(dto.ProcessedItems, Is.EqualTo(run.ProcessedItems));
            Assert.That(dto.SucceededItems, Is.EqualTo(run.SucceededItems));
            Assert.That(dto.FailedItems, Is.EqualTo(run.FailedItems));
            Assert.That(dto.CurrentStepIndex, Is.EqualTo(run.CurrentStepIndex));
        });
    }

    [Test]
    public async Task HandleAsync_WhenRunHasStepResults_MapsStepResults()
    {
        var run = ImportScriptRunBuilder.Running();
        var startedAt = DateTimeOffset.UtcNow;
        run.BeginStep(0, "FetchStadiumsStep", startedAt);
        _runRepo.Setup(r => r.GetByIdAsync(run.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);

        var result = await _sut.HandleAsync(new GetImportScriptRunQuery(run.Id));

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.StepResults, Has.Count.EqualTo(1));
        var step = result.Value.StepResults[0];
        Assert.Multiple(() =>
        {
            Assert.That(step.StepIndex, Is.EqualTo(0));
            Assert.That(step.StepName, Is.EqualTo("FetchStadiumsStep"));
            Assert.That(step.Status, Is.EqualTo("Running"));
        });
    }
}
