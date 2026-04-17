using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Importing;
using ImportService.Tests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace ImportService.Tests.Infrastructure.Importing;

[TestFixture]
public class ImportRowProcessorTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private Mock<IImportJobRepository> _jobRepo;
    private Mock<IImportRowRepository> _rowRepo;
    private Mock<IUnitOfWork> _unitOfWork;
    private ImportRowProcessor _sut;

    [SetUp]
    public void SetUp()
    {
        _jobRepo = new Mock<IImportJobRepository>();
        _rowRepo = new Mock<IImportRowRepository>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _sut = new ImportRowProcessor(_jobRepo.Object, _rowRepo.Object, _unitOfWork.Object, Clock,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<ImportRowProcessor>.Instance);
    }

    // ── ClaimAsync ──────────────────────────────────────────────────────────

    [Test]
    public async Task ClaimAsync_WhenPendingRow_MarksProcessingAndCommits()
    {
        var row = ImportRowBuilder.Pending();
        _rowRepo.Setup(r => r.GetByIdAsync(row.Id, It.IsAny<CancellationToken>())).ReturnsAsync(row);

        await _sut.ClaimAsync(row.Id, CancellationToken.None);

        Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Processing));
        _rowRepo.Verify(r => r.Update(row), Times.Once);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ClaimAsync_WhenRowNotFound_DoesNotCommit()
    {
        var id = ImportRowId.New();
        _rowRepo.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportErrors.RowNotFound(id));

        await _sut.ClaimAsync(id, CancellationToken.None);

        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── CompleteAsync ───────────────────────────────────────────────────────

    [Test]
    public async Task CompleteAsync_MarksRowSucceededAndRecordsJobOutcome()
    {
        var job = ImportJobBuilder.Processing(totalRows: 1);
        var row = ImportRowBuilder.Processing(job.Id);

        _rowRepo.Setup(r => r.GetByIdAsync(row.Id, It.IsAny<CancellationToken>())).ReturnsAsync(row);
        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var now = Clock.GetUtcNow();
        await _sut.CompleteAsync(row.Id, now, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Succeeded));
            Assert.That(row.ProcessedAt, Is.EqualTo(now));
            Assert.That(job.SucceededRows, Is.EqualTo(1));
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Completed));
        });
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── FailAsync ────────────────────────────────────────────────────────────

    [Test]
    public async Task FailAsync_WhenJobIsProcessing_MarksRowFailedAndRecordsOutcome()
    {
        var job = ImportJobBuilder.Processing(totalRows: 1);
        var row = ImportRowBuilder.Processing(job.Id);

        _rowRepo.Setup(r => r.GetByIdAsync(row.Id, It.IsAny<CancellationToken>())).ReturnsAsync(row);
        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var now = Clock.GetUtcNow();
        await _sut.FailAsync(row.Id, "gRPC error", now, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Failed));
            Assert.That(row.ErrorMessage, Is.EqualTo("gRPC error"));
            Assert.That(job.FailedRows, Is.EqualTo(1));
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Failed));
        });
    }

    [Test]
    public async Task FailAsync_WhenJobIsResolving_MarksRowFailedWithoutRecordingJobOutcome()
    {
        var job = ImportJobBuilder.AllOrNothingPending(totalRows: 2);
        job.MarkResolving();
        job.ClearDomainEvents();

        var row = ImportRowBuilder.Pending(job.Id); // still Pending during resolution pass

        _rowRepo.Setup(r => r.GetByIdAsync(row.Id, It.IsAny<CancellationToken>())).ReturnsAsync(row);
        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var now = Clock.GetUtcNow();
        await _sut.FailAsync(row.Id, "[Resolution] Name is required.", now, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Failed));
            // Job counters must NOT be updated — job should remain in Resolving status
            Assert.That(job.FailedRows, Is.EqualTo(0));
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Resolving));
        });
        // Job.Update should not be called for resolution failures
        _jobRepo.Verify(r => r.Update(job), Times.Never);
    }
}
