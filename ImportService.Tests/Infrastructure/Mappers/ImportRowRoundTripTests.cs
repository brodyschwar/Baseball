using ImportService.Application;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Persistence.Mappers;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.Extensions.Time.Testing;

namespace ImportService.Tests.Infrastructure.Mappers;

[TestFixture]
public class ImportRowRoundTripTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 4, 1, 10, 0, 0, TimeSpan.Zero));

    private readonly ImportRowMapper _mapper = new();
    private readonly ImportRowRehydrator _rehydrator = new();

    private const string Payload = """{"ExternalId":"NL","Name":"National League","Abbreviation":"NL"}""";

    [Test]
    public void MapThenRehydrate_Pending_RoundTrips()
    {
        var jobId = ImportJobId.New();
        var original = ImportRow.Stage(
            jobId, EntityType.League, ImportSource.Retrosheet, "NL", Payload, Clock);

        var model = new ImportRowPersistenceModel { Id = original.Id.Value };
        _mapper.Map(original, model);

        var result = _rehydrator.Rehydrate(model);
        Assert.That(result.IsError, Is.False);
        var rehydrated = result.Value;

        Assert.Multiple(() =>
        {
            Assert.That(rehydrated.Id, Is.EqualTo(original.Id));
            Assert.That(rehydrated.ImportJobId, Is.EqualTo(original.ImportJobId));
            Assert.That(rehydrated.EntityType, Is.EqualTo(original.EntityType));
            Assert.That(rehydrated.Source, Is.EqualTo(original.Source));
            Assert.That(rehydrated.ExternalId, Is.EqualTo(original.ExternalId));
            Assert.That(rehydrated.RawPayload, Is.EqualTo(original.RawPayload));
            Assert.That(rehydrated.ResolvedAction, Is.Null);
            Assert.That(rehydrated.Status, Is.EqualTo(original.Status));
            Assert.That(rehydrated.ErrorMessage, Is.Null);
            Assert.That(rehydrated.ProcessedAt, Is.Null);
        });
    }

    [Test]
    public void MapThenRehydrate_Failed_RoundTrips()
    {
        var jobId = ImportJobId.New();
        var original = ImportRow.Stage(
            jobId, EntityType.Conference, ImportSource.Retrosheet, "NL-AM", Payload, Clock);
        original.MarkProcessing();
        var processedAt = new DateTimeOffset(2025, 4, 1, 10, 5, 0, TimeSpan.Zero);
        original.MarkFailed("gRPC NOT_FOUND", processedAt, Clock);

        var model = new ImportRowPersistenceModel { Id = original.Id.Value };
        _mapper.Map(original, model);

        var result = _rehydrator.Rehydrate(model);
        Assert.That(result.IsError, Is.False);
        var rehydrated = result.Value;

        Assert.Multiple(() =>
        {
            Assert.That(rehydrated.Status, Is.EqualTo(ImportRowStatus.Failed));
            Assert.That(rehydrated.ErrorMessage, Is.EqualTo("gRPC NOT_FOUND"));
            Assert.That(rehydrated.ProcessedAt, Is.EqualTo(processedAt));
        });
    }

    [Test]
    public void Map_SetsPriorityFromImportPriority()
    {
        var row = ImportRow.Stage(
            ImportJobId.New(), EntityType.Division, ImportSource.Retrosheet, "AL-WEST", Payload, Clock);

        var model = new ImportRowPersistenceModel { Id = row.Id.Value };
        _mapper.Map(row, model);

        Assert.That(model.Priority, Is.EqualTo(ImportPriority.For(EntityType.Division)));
    }

    [Test]
    public void Rehydrate_WithUnknownStatus_ReturnsError()
    {
        var model = new ImportRowPersistenceModel
        {
            Id = Guid.NewGuid(), ImportJobId = Guid.NewGuid(),
            EntityType = "League", Source = "Retrosheet",
            ExternalId = "NL", RawPayload = Payload, Status = "UNKNOWN",
        };

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.True);
    }

    [Test]
    public void MapThenRehydrate_Succeeded_RoundTrips()
    {
        var jobId = ImportJobId.New();
        var original = ImportRow.Stage(
            jobId, EntityType.Stadium, ImportSource.MlbStatsApi, "4", Payload, Clock);
        original.MarkProcessing();
        var processedAt = new DateTimeOffset(2025, 4, 1, 10, 2, 0, TimeSpan.Zero);
        original.MarkSucceeded(processedAt, Clock);

        var model = new ImportRowPersistenceModel { Id = original.Id.Value };
        _mapper.Map(original, model);

        var result = _rehydrator.Rehydrate(model);
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Status, Is.EqualTo(ImportRowStatus.Succeeded));
        Assert.That(result.Value.ProcessedAt, Is.EqualTo(processedAt));
    }
}
