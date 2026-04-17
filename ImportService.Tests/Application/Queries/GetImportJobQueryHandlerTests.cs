using ErrorOr;
using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Errors;
using ImportService.Application.Models;
using ImportService.Application.Queries.GetImportJob;
using ImportService.Domain.ValueObjects;
using Moq;

namespace ImportService.Tests.Application.Queries;

[TestFixture]
public class GetImportJobQueryHandlerTests
{
    private Mock<IImportDbQueryContext> _db;
    private GetImportJobQueryHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _db = new Mock<IImportDbQueryContext>();
        _sut = new GetImportJobQueryHandler(_db.Object);
    }

    [Test]
    public async Task HandleAsync_WhenJobNotFound_ReturnsNotFoundError()
    {
        var jobId = ImportJobId.New();
        _db.Setup(d => d.GetJobByIdAsync(jobId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ImportJobDto?)null);

        var result = await _sut.HandleAsync(new GetImportJobQuery(jobId));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
        Assert.That(result.FirstError.Code, Is.EqualTo(ImportErrors.JobNotFound(jobId).Code));
    }

    [Test]
    public async Task HandleAsync_WhenJobFound_ReturnsDto()
    {
        var jobId = ImportJobId.New();
        var createdAt = new DateTimeOffset(2025, 4, 1, 10, 0, 0, TimeSpan.Zero);
        var dto = new ImportJobDto(
            jobId.Value, "leagues.csv", "League", "Retrosheet",
            "SkipExisting", "ContinueOnError",
            "Pending", false, 5, 0, 0, createdAt, null);

        _db.Setup(d => d.GetJobByIdAsync(jobId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await _sut.HandleAsync(new GetImportJobQuery(jobId));

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.SameAs(dto));
    }

    [Test]
    public async Task HandleAsync_WhenJobCompleted_ReturnsDtoWithCompletedAt()
    {
        var jobId = ImportJobId.New();
        var createdAt = new DateTimeOffset(2025, 4, 1, 10, 0, 0, TimeSpan.Zero);
        var completedAt = new DateTimeOffset(2025, 4, 1, 11, 0, 0, TimeSpan.Zero);
        var dto = new ImportJobDto(
            jobId.Value, "leagues.csv", "League", "Retrosheet",
            "SkipExisting", "ContinueOnError",
            "Completed", false, 2, 2, 0, createdAt, completedAt);

        _db.Setup(d => d.GetJobByIdAsync(jobId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await _sut.HandleAsync(new GetImportJobQuery(jobId));

        Assert.That(result.IsError, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Status, Is.EqualTo("Completed"));
            Assert.That(result.Value.SucceededRows, Is.EqualTo(2));
            Assert.That(result.Value.CompletedAt, Is.EqualTo(completedAt));
        });
    }
}
