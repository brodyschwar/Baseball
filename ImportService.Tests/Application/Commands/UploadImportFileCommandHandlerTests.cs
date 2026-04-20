using ErrorOr;
using ImportService.Application.Abstractions.Parsing;
using ImportService.Application.Abstractions.Pipeline;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Commands.UploadImportFile;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportJob;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace ImportService.Tests.Application.Commands;

[TestFixture]
public class UploadImportFileCommandHandlerTests
{
    private Mock<IImportJobRepository> _jobRepo;
    private Mock<IImportRowRepository> _rowRepo;
    private Mock<IUnitOfWork> _unitOfWork;
    private Mock<ICsvParserFactory> _parserFactory;
    private Mock<IImportPipelineDispatcher> _pipelineDispatcher;
    private FakeTimeProvider _clock;
    private UploadImportFileCommandHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _jobRepo = new Mock<IImportJobRepository>();
        _rowRepo = new Mock<IImportRowRepository>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _parserFactory = new Mock<ICsvParserFactory>();
        _pipelineDispatcher = new Mock<IImportPipelineDispatcher>();
        _clock = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));
        _sut = new UploadImportFileCommandHandler(
            _jobRepo.Object, _rowRepo.Object, _unitOfWork.Object, _parserFactory.Object, _pipelineDispatcher.Object, _clock);
    }

    private static UploadImportFileCommand MakeCommand(Stream? stream = null) =>
        new("teams.csv", EntityType.Team, ImportSource.MlbStatsApi,
            stream ?? new MemoryStream(), AllOrNothing: false);

    [Test]
    public async Task HandleAsync_WhenNoParserRegistered_ReturnsValidationError()
    {
        ICsvParser<object> dummy = null!;
        _pipelineDispatcher.Setup(d => d.IsRegistered(EntityType.Team)).Returns(true);
        _parserFactory.Setup(f => f.TryGetParser(EntityType.Team, ImportSource.MlbStatsApi, out dummy))
            .Returns(false);

        var result = await _sut.HandleAsync(MakeCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Import.NoParserRegistered"));
    }

    [Test]
    public async Task HandleAsync_WhenParserReturnsNoDtos_ReturnsValidationError()
    {
        var parser = new Mock<ICsvParser<object>>();
        parser.Setup(p => p.Parse(It.IsAny<Stream>())).Returns([]);
        var parserObj = (ICsvParser<object>)parser.Object;
        _pipelineDispatcher.Setup(d => d.IsRegistered(EntityType.Team)).Returns(true);
        _parserFactory.Setup(f => f.TryGetParser(EntityType.Team, ImportSource.MlbStatsApi, out parserObj))
            .Returns(true);

        var result = await _sut.HandleAsync(MakeCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Import.EmptyFile"));
    }

    [Test]
    public async Task HandleAsync_WhenValid_CreatesJobAndRowsAndCommits()
    {
        var dto = new TeamRowDto("108", "Los Angeles", "Angels", "LAA", 1961, 1, 1, "108", "ANA");
        var parser = new Mock<ICsvParser<object>>();
        parser.Setup(p => p.Parse(It.IsAny<Stream>())).Returns([dto]);
        var parserObj = (ICsvParser<object>)parser.Object;
        _pipelineDispatcher.Setup(d => d.IsRegistered(EntityType.Team)).Returns(true);
        _parserFactory.Setup(f => f.TryGetParser(EntityType.Team, ImportSource.MlbStatsApi, out parserObj))
            .Returns(true);

        _jobRepo.Setup(r => r.AddAsync(It.IsAny<ImportJob>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _rowRepo.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<ImportRow>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _sut.HandleAsync(MakeCommand());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.InstanceOf<ImportJobId>());

        _jobRepo.Verify(r => r.AddAsync(
            It.Is<ImportJob>(j => j.TotalRows == 1 && j.EntityType == EntityType.Team),
            It.IsAny<CancellationToken>()), Times.Once);
        _rowRepo.Verify(r => r.AddRangeAsync(
            It.Is<IEnumerable<ImportRow>>(rows => rows.Count() == 1),
            It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_WhenCommitReturnsUniqueViolation_ReturnsConflictError()
    {
        var dto = new TeamRowDto("108", "Los Angeles", "Angels", "LAA", 1961, 1, 1, "108", "ANA");
        var parser = new Mock<ICsvParser<object>>();
        parser.Setup(p => p.Parse(It.IsAny<Stream>())).Returns([dto]);
        var parserObj = (ICsvParser<object>)parser.Object;
        _pipelineDispatcher.Setup(d => d.IsRegistered(EntityType.Team)).Returns(true);
        _parserFactory.Setup(f => f.TryGetParser(EntityType.Team, ImportSource.MlbStatsApi, out parserObj))
            .Returns(true);

        _jobRepo.Setup(r => r.AddAsync(It.IsAny<ImportJob>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _rowRepo.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<ImportRow>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Custom(0, IUnitOfWork.UniqueViolationCode, "unique constraint"));

        var result = await _sut.HandleAsync(MakeCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Import.DuplicateExternalId"));
    }

    [Test]
    public async Task HandleAsync_WhenJobRepoFails_DoesNotAddRows()
    {
        var dto = new TeamRowDto("108", "Los Angeles", "Angels", "LAA", 1961, 1, 1, "108", "ANA");
        var parser = new Mock<ICsvParser<object>>();
        parser.Setup(p => p.Parse(It.IsAny<Stream>())).Returns([dto]);
        var parserObj = (ICsvParser<object>)parser.Object;
        _pipelineDispatcher.Setup(d => d.IsRegistered(EntityType.Team)).Returns(true);
        _parserFactory.Setup(f => f.TryGetParser(EntityType.Team, ImportSource.MlbStatsApi, out parserObj))
            .Returns(true);

        _jobRepo.Setup(r => r.AddAsync(It.IsAny<ImportJob>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Failure("Repo.Failure", "db error"));

        var result = await _sut.HandleAsync(MakeCommand());

        Assert.That(result.IsError, Is.True);
        _rowRepo.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<ImportRow>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
