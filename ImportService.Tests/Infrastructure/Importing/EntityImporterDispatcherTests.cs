using ImportService.Application.Abstractions.Importing;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;
using ImportService.Infrastructure.Importing;
using ImportService.Tests.Builders;
using Moq;

namespace ImportService.Tests.Infrastructure.Importing;

[TestFixture]
public class EntityImporterDispatcherTests
{
    private Mock<IEntityImporter> _leagueImporter;
    private EntityImporterDispatcher _sut;

    [SetUp]
    public void SetUp()
    {
        _leagueImporter = new Mock<IEntityImporter>();
        _leagueImporter.Setup(i => i.EntityType).Returns(EntityType.League);
        _sut = new EntityImporterDispatcher([_leagueImporter.Object]);
    }

    [Test]
    public async Task DispatchImportAsync_WhenNoImporterRegistered_ReturnsFailure()
    {
        // Stadium has no registered importer in this sut
        var row = ImportRowBuilder.Pending(entityType: EntityType.Stadium);

        var result = await _sut.DispatchImportAsync(row, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.ErrorMessage, Does.Contain("No importer registered"));
    }

    [Test]
    public async Task DispatchImportAsync_WithLeagueRow_DeserializesAndDelegates()
    {
        var row = ImportRowBuilder.Pending(entityType: EntityType.League);
        _leagueImporter.Setup(i => i.ImportAsync(It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportResult.Success());

        var result = await _sut.DispatchImportAsync(row, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        _leagueImporter.Verify(i =>
            i.ImportAsync(It.Is<object>(d => d is LeagueRowDto), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task DispatchValidateAsync_WithLeagueRow_DelegatesValidation()
    {
        var row = ImportRowBuilder.Pending(entityType: EntityType.League);
        _leagueImporter.Setup(i => i.ValidateAsync(It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportResult.Failure("Name is required."));

        var result = await _sut.DispatchValidateAsync(row, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.ErrorMessage, Is.EqualTo("Name is required."));
    }

    [Test]
    public async Task DispatchImportAsync_WhenImporterReturnsSuccess_PropagatesSuccess()
    {
        var row = ImportRowBuilder.Pending(entityType: EntityType.League);
        _leagueImporter.Setup(i => i.ImportAsync(It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportResult.Success());

        var result = await _sut.DispatchImportAsync(row, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
    }
}
