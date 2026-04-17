using ImportService.Domain.Enums;
using ImportService.Domain.ImportJob;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Persistence.Mappers;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.Extensions.Time.Testing;

namespace ImportService.Tests.Infrastructure.Mappers;

[TestFixture]
public class ImportJobRoundTripTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 4, 1, 10, 0, 0, TimeSpan.Zero));

    private readonly ImportJobMapper _mapper = new();
    private readonly ImportJobRehydrator _rehydrator = new();

    [Test]
    public void MapThenRehydrate_Pending_RoundTrips()
    {
        var original = ImportJob.Create(
            "leagues.csv", EntityType.League, ImportSource.Retrosheet,
            totalRows: 5, ConflictMode.SkipExisting, FailureMode.ContinueOnError,
            allOrNothing: false, Clock);

        var model = new ImportJobPersistenceModel { Id = original.Id.Value };
        _mapper.Map(original, model);

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var rehydrated = result.Value;

        Assert.Multiple(() =>
        {
            Assert.That(rehydrated.Id, Is.EqualTo(original.Id));
            Assert.That(rehydrated.FileName, Is.EqualTo(original.FileName));
            Assert.That(rehydrated.EntityType, Is.EqualTo(original.EntityType));
            Assert.That(rehydrated.Source, Is.EqualTo(original.Source));
            Assert.That(rehydrated.ConflictMode, Is.EqualTo(original.ConflictMode));
            Assert.That(rehydrated.FailureMode, Is.EqualTo(original.FailureMode));
            Assert.That(rehydrated.Status, Is.EqualTo(original.Status));
            Assert.That(rehydrated.AllOrNothing, Is.EqualTo(original.AllOrNothing));
            Assert.That(rehydrated.TotalRows, Is.EqualTo(original.TotalRows));
            Assert.That(rehydrated.SucceededRows, Is.EqualTo(original.SucceededRows));
            Assert.That(rehydrated.FailedRows, Is.EqualTo(original.FailedRows));
            Assert.That(rehydrated.CompletedAt, Is.EqualTo(original.CompletedAt));
        });
    }

    [Test]
    public void MapThenRehydrate_CompletedJob_RoundTrips()
    {
        var original = ImportJob.Create(
            "stadiums.csv", EntityType.Stadium, ImportSource.MlbStatsApi,
            totalRows: 1, ConflictMode.Blind, FailureMode.StopOnFirstFailure,
            allOrNothing: true, Clock);
        original.MarkResolving();
        original.MarkProcessing();
        original.RecordRowOutcome(succeeded: true, Clock);

        var model = new ImportJobPersistenceModel { Id = original.Id.Value };
        _mapper.Map(original, model);

        var result = _rehydrator.Rehydrate(model);
        Assert.That(result.IsError, Is.False);
        var rehydrated = result.Value;

        Assert.Multiple(() =>
        {
            Assert.That(rehydrated.Status, Is.EqualTo(ImportJobStatus.Completed));
            Assert.That(rehydrated.SucceededRows, Is.EqualTo(1));
            Assert.That(rehydrated.FailedRows, Is.Zero);
            Assert.That(rehydrated.CompletedAt, Is.Not.Null);
        });
    }

    [Test]
    public void Rehydrate_WithUnknownStatus_ReturnsError()
    {
        var model = new ImportJobPersistenceModel
        {
            Id = Guid.NewGuid(), FileName = "x.csv", EntityType = "League",
            Source = "Retrosheet", Status = "INVALID_STATUS",
            TotalRows = 1, CreatedAt = DateTimeOffset.UtcNow,
        };

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.True);
    }

    [Test]
    public void Map_PreservesAllOrNothingFlag()
    {
        var job = ImportJob.Create(
            "leagues.csv", EntityType.League, ImportSource.Retrosheet,
            totalRows: 3, ConflictMode.SkipExisting, FailureMode.ContinueOnError,
            allOrNothing: true, Clock);

        var model = new ImportJobPersistenceModel { Id = job.Id.Value };
        _mapper.Map(job, model);

        Assert.That(model.AllOrNothing, Is.True);
    }
}
