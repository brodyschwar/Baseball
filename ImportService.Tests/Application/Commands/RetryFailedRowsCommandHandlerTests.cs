using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Commands.RetryFailedRows;
using ImportService.Application.Errors;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using ImportService.Tests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace ImportService.Tests.Application.Commands;

[TestFixture]
public class RetryFailedRowsCommandHandlerTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private Mock<IImportJobRepository> _jobRepo;
    private Mock<IImportRowRepository> _rowRepo;
    private Mock<IUnitOfWork> _unitOfWork;
    private RetryFailedRowsCommandHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _jobRepo = new Mock<IImportJobRepository>();
        _rowRepo = new Mock<IImportRowRepository>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _sut = new RetryFailedRowsCommandHandler(_jobRepo.Object, _rowRepo.Object, _unitOfWork.Object, Clock);
    }

    [Test]
    public async Task HandleAsync_WhenJobNotFound_ReturnsNotFoundError()
    {
        var jobId = ImportJobId.New();
        _jobRepo.Setup(r => r.GetByIdAsync(jobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportErrors.JobNotFound(jobId));

        var result = await _sut.HandleAsync(new RetryFailedRowsCommand(jobId));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_WhenJobNotFailed_ReturnsValidationError()
    {
        var job = ImportJobBuilder.Processing(totalRows: 3);
        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);

        var result = await _sut.HandleAsync(new RetryFailedRowsCommand(job.Id));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Import.JobNotFailed"));
    }

    [Test]
    public async Task HandleAsync_WhenJobFailedWithNoFailedRows_ReturnsSuccess()
    {
        var job = ImportJobBuilder.Processing(totalRows: 1);
        job.RecordRowOutcome(succeeded: false, Clock);
        job.ClearDomainEvents();

        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        _rowRepo.Setup(r => r.GetByJobIdAsync(job.Id, ImportRowStatus.Failed, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ImportRow>().AsReadOnly());

        var result = await _sut.HandleAsync(new RetryFailedRowsCommand(job.Id));

        Assert.That(result.IsError, Is.False);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_WhenJobHasFailedRows_ResetsRowsAndCommits()
    {
        var job = ImportJobBuilder.Processing(totalRows: 2);
        job.RecordRowOutcome(succeeded: true, Clock);
        job.RecordRowOutcome(succeeded: false, Clock);
        job.ClearDomainEvents();

        var failedRow = ImportRowBuilder.Failed(job.Id);

        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        _rowRepo.Setup(r => r.GetByJobIdAsync(job.Id, ImportRowStatus.Failed, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ImportRow> { failedRow }.AsReadOnly());
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _sut.HandleAsync(new RetryFailedRowsCommand(job.Id));

        Assert.That(result.IsError, Is.False);
        Assert.That(failedRow.Status, Is.EqualTo(ImportRowStatus.Pending));
        Assert.That(job.FailedRows, Is.EqualTo(0));

        _rowRepo.Verify(r => r.Update(failedRow), Times.Once);
        _jobRepo.Verify(r => r.Update(job), Times.Once);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_WhenCommitFails_ReturnsErrors()
    {
        var job = ImportJobBuilder.Processing(totalRows: 1);
        job.RecordRowOutcome(succeeded: false, Clock);
        job.ClearDomainEvents();

        var failedRow = ImportRowBuilder.Failed(job.Id);

        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        _rowRepo.Setup(r => r.GetByJobIdAsync(job.Id, ImportRowStatus.Failed, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ImportRow> { failedRow }.AsReadOnly());
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Failure("Db.Error", "connection lost"));

        var result = await _sut.HandleAsync(new RetryFailedRowsCommand(job.Id));

        Assert.That(result.IsError, Is.True);
    }
}
