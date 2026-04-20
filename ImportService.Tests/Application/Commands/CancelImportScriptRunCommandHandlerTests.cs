using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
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
    private Mock<IImportScriptCancellationRegistry> _cancellationRegistry;
    private CancelImportScriptRunCommandHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _runRepo = new Mock<IImportScriptRunRepository>();
        _cancellationRegistry = new Mock<IImportScriptCancellationRegistry>();
        _sut = new CancelImportScriptRunCommandHandler(_runRepo.Object, _cancellationRegistry.Object);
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
    public async Task HandleAsync_WhenRunIsRunning_SignalsCancellation()
    {
        var run = ImportScriptRunBuilder.Running();
        _runRepo.Setup(r => r.GetByIdAsync(run.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(run);

        var result = await _sut.HandleAsync(new CancelImportScriptRunCommand(run.Id));

        Assert.That(result.IsError, Is.False);
        _cancellationRegistry.Verify(c => c.TryCancel(run.Id), Times.Once);
    }

}
