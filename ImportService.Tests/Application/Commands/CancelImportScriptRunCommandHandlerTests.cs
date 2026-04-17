using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Commands.CancelImportScriptRun;
using ImportService.Application.Errors;
using ImportService.Domain.Enums;
using ImportService.Tests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace ImportService.Tests.Application.Commands;

[TestFixture]
public class CancelImportScriptRunCommandHandlerTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private Mock<IImportScriptRunRepository> _runRepo;
    private Mock<IUnitOfWork> _unitOfWork;
    private CancelImportScriptRunCommandHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _runRepo = new Mock<IImportScriptRunRepository>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _sut = new CancelImportScriptRunCommandHandler(_runRepo.Object, _unitOfWork.Object, Clock);
    }

    [Test]
    public async Task HandleAsync_WhenRunNotFound_ReturnsNotFoundError()
    {
        var run = ImportScriptRunBuilder.Running();
        _runRepo.Setup(r => r.GetByIdAsync(run.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportErrors.ScriptRunNotFound(run.Id));

        var result = await _sut.HandleAsync(new CancelImportScriptRunCommand(run.Id));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_WhenRunIsPending_ReturnsConflictError()
    {
        var run = ImportScriptRunBuilder.Pending();
        _runRepo.Setup(r => r.GetByIdAsync(run.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);

        var result = await _sut.HandleAsync(new CancelImportScriptRunCommand(run.Id));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("ImportScriptRun.NotCancellable"));
    }

    [Test]
    public async Task HandleAsync_WhenRunIsRunning_CancelsAndCommits()
    {
        var run = ImportScriptRunBuilder.Running();
        _runRepo.Setup(r => r.GetByIdAsync(run.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _sut.HandleAsync(new CancelImportScriptRunCommand(run.Id));

        Assert.That(result.IsError, Is.False);
        Assert.That(run.Status, Is.EqualTo(ImportScriptRunStatus.Cancelled));
        _runRepo.Verify(r => r.Update(run), Times.Once);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_WhenCommitFails_ReturnsErrors()
    {
        var run = ImportScriptRunBuilder.Running();
        _runRepo.Setup(r => r.GetByIdAsync(run.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Failure("Db.Error", "connection lost"));

        var result = await _sut.HandleAsync(new CancelImportScriptRunCommand(run.Id));

        Assert.That(result.IsError, Is.True);
    }
}
