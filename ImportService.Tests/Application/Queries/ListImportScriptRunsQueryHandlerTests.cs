using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Queries.ListImportScriptRuns;
using ImportService.Tests.Builders;
using Moq;

namespace ImportService.Tests.Application.Queries;

[TestFixture]
public class ListImportScriptRunsQueryHandlerTests
{
    private Mock<IImportScriptRunRepository> _runRepo;
    private ListImportScriptRunsQueryHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _runRepo = new Mock<IImportScriptRunRepository>();
        _sut = new ListImportScriptRunsQueryHandler(_runRepo.Object);
    }

    [Test]
    public async Task HandleAsync_WhenNoRuns_ReturnsEmptyPagedResult()
    {
        _runRepo.Setup(r => r.GetPagedAsync(null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _runRepo.Setup(r => r.CountAsync(null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var result = await _sut.HandleAsync(new ListImportScriptRunsQuery(null, null, 1, 20));

        Assert.That(result.IsError, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Items, Is.Empty);
            Assert.That(result.Value.TotalCount, Is.Zero);
            Assert.That(result.Value.Page, Is.EqualTo(1));
            Assert.That(result.Value.PageSize, Is.EqualTo(20));
        });
    }

    [Test]
    public async Task HandleAsync_MapsRunsToDtos()
    {
        var run1 = ImportScriptRunBuilder.Pending();
        var run2 = ImportScriptRunBuilder.Running();

        _runRepo.Setup(r => r.GetPagedAsync(null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync([run1, run2]);
        _runRepo.Setup(r => r.CountAsync(null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var result = await _sut.HandleAsync(new ListImportScriptRunsQuery(null, null, 1, 20));

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Items, Has.Count.EqualTo(2));
        Assert.That(result.Value.TotalCount, Is.EqualTo(2));
    }

    [Test]
    public async Task HandleAsync_PassesFiltersToRepository()
    {
        _runRepo.Setup(r => r.GetPagedAsync("mlb-stadiums", "Completed", 2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _runRepo.Setup(r => r.CountAsync("mlb-stadiums", "Completed", It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        await _sut.HandleAsync(new ListImportScriptRunsQuery("mlb-stadiums", "Completed", 2, 10));

        _runRepo.Verify(r => r.GetPagedAsync("mlb-stadiums", "Completed", 2, 10, It.IsAny<CancellationToken>()), Times.Once);
        _runRepo.Verify(r => r.CountAsync("mlb-stadiums", "Completed", It.IsAny<CancellationToken>()), Times.Once);
    }
}
