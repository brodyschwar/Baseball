using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Application.Models;
using ImportService.Application.Queries.GetImportJob;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;
using ImportService.Tests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace ImportService.Tests.Application.Queries;

[TestFixture]
public class GetImportJobQueryHandlerTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private Mock<IImportJobRepository> _jobRepo;
    private GetImportJobQueryHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _jobRepo = new Mock<IImportJobRepository>();
        _sut = new GetImportJobQueryHandler(_jobRepo.Object);
    }

    [Test]
    public async Task HandleAsync_WhenJobNotFound_ReturnsNotFoundError()
    {
        var jobId = ImportJobId.New();
        _jobRepo.Setup(r => r.GetByIdAsync(jobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportErrors.JobNotFound(jobId));

        var result = await _sut.HandleAsync(new GetImportJobQuery(jobId));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_WhenJobFound_ReturnsMappedDto()
    {
        var job = ImportJobBuilder.Pending(EntityType.League, ImportSource.Retrosheet, totalRows: 5);

        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);

        var result = await _sut.HandleAsync(new GetImportJobQuery(job.Id));

        Assert.That(result.IsError, Is.False);
        var dto = result.Value;
        Assert.Multiple(() =>
        {
            Assert.That(dto, Is.InstanceOf<ImportJobDto>());
            Assert.That(dto.Id, Is.EqualTo(job.Id.Value));
            Assert.That(dto.FileName, Is.EqualTo("leagues.csv"));
            Assert.That(dto.EntityType, Is.EqualTo("League"));
            Assert.That(dto.Source, Is.EqualTo("Retrosheet"));
            Assert.That(dto.Status, Is.EqualTo("Pending"));
            Assert.That(dto.AllOrNothing, Is.False);
            Assert.That(dto.TotalRows, Is.EqualTo(5));
            Assert.That(dto.SucceededRows, Is.Zero);
            Assert.That(dto.FailedRows, Is.Zero);
            Assert.That(dto.CompletedAt, Is.Null);
        });
    }

    [Test]
    public async Task HandleAsync_WhenJobCompleted_ReturnsCompletedDto()
    {
        var job = ImportJobBuilder.Processing(totalRows: 2);
        job.RecordRowOutcome(succeeded: true, Clock);
        job.RecordRowOutcome(succeeded: true, Clock);
        job.ClearDomainEvents();

        _jobRepo.Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);

        var result = await _sut.HandleAsync(new GetImportJobQuery(job.Id));

        Assert.That(result.IsError, Is.False);
        var dto = result.Value;
        Assert.Multiple(() =>
        {
            Assert.That(dto.Status, Is.EqualTo("Completed"));
            Assert.That(dto.SucceededRows, Is.EqualTo(2));
            Assert.That(dto.FailedRows, Is.Zero);
            Assert.That(dto.CompletedAt, Is.Not.Null);
        });
    }
}
