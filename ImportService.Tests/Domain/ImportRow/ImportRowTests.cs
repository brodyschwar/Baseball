using ImportService.Domain;
using ImportService.Domain.Enums;
using ImportService.Domain.Events;
using ImportService.Domain.ValueObjects;
using ImportService.Tests.Builders;
using Microsoft.Extensions.Time.Testing;
using DomainImportRow = ImportService.Domain.ImportRow.ImportRow;

namespace ImportService.Tests.Domain.ImportRow;

[TestFixture]
public class ImportRowTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 4, 1, 10, 0, 0, TimeSpan.Zero));

    private static readonly DateTimeOffset ProcessedAt =
        new(2025, 4, 1, 10, 1, 0, TimeSpan.Zero);

    // --- Stage ---

    [Test]
    public void Stage_WhenValid_SetsFieldsAndRaisesEvent()
    {
        var jobId = ImportJobId.New();
        const string payload = """{"ExternalId":"NL","Name":"National League","Abbreviation":"NL"}""";

        var row = DomainImportRow.Stage(
            jobId, EntityType.League, ImportSource.Retrosheet, "NL", payload, Clock);

        Assert.Multiple(() =>
        {
            Assert.That(row.ImportJobId, Is.EqualTo(jobId));
            Assert.That(row.EntityType, Is.EqualTo(EntityType.League));
            Assert.That(row.Source, Is.EqualTo(ImportSource.Retrosheet));
            Assert.That(row.ExternalId, Is.EqualTo("NL"));
            Assert.That(row.RawPayload, Is.EqualTo(payload));
            Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Pending));
            Assert.That(row.ErrorMessage, Is.Null);
            Assert.That(row.ProcessedAt, Is.Null);
        });

        Assert.That(row.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(row.DomainEvents[0], Is.InstanceOf<ImportRowStaged>());
        var evt = (ImportRowStaged)row.DomainEvents[0];
        Assert.That(evt.ImportRowId, Is.EqualTo(row.Id));
        Assert.That(evt.ExternalId, Is.EqualTo("NL"));
    }

    [Test]
    public void Stage_WhenExternalIdEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            DomainImportRow.Stage(ImportJobId.New(), EntityType.League, ImportSource.Retrosheet, "", "{}", Clock));
    }

    [Test]
    public void Stage_WhenRawPayloadEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            DomainImportRow.Stage(ImportJobId.New(), EntityType.League, ImportSource.Retrosheet, "NL", "", Clock));
    }

    // --- MarkProcessing ---

    [Test]
    public void MarkProcessing_WhenPending_TransitionsToProcessing()
    {
        var row = ImportRowBuilder.Pending();

        row.MarkProcessing();

        Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Processing));
    }

    [Test]
    public void MarkProcessing_WhenAlreadyProcessing_IsIdempotent()
    {
        var row = ImportRowBuilder.Processing();

        Assert.DoesNotThrow(() => row.MarkProcessing());
        Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Processing));
    }

    [Test]
    public void MarkProcessing_WhenSucceeded_IsIdempotent()
    {
        var row = ImportRowBuilder.Processing();
        row.MarkSucceeded(ProcessedAt, Clock);

        Assert.DoesNotThrow(() => row.MarkProcessing());
        Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Succeeded));
    }

    [Test]
    public void MarkProcessing_WhenFailed_ThrowsDomainException()
    {
        var row = ImportRowBuilder.Failed();

        Assert.Throws<DomainException>(() => row.MarkProcessing());
    }

    // --- MarkSucceeded ---

    [Test]
    public void MarkSucceeded_WhenProcessing_TransitionsAndRaisesEvent()
    {
        var row = ImportRowBuilder.Processing();

        row.MarkSucceeded(ProcessedAt, Clock);

        Assert.Multiple(() =>
        {
            Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Succeeded));
            Assert.That(row.ProcessedAt, Is.EqualTo(ProcessedAt));
            Assert.That(row.ErrorMessage, Is.Null);
        });

        Assert.That(row.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(row.DomainEvents[0], Is.InstanceOf<ImportRowSucceeded>());
    }

    [Test]
    public void MarkSucceeded_WhenNotProcessing_ThrowsDomainException()
    {
        var row = ImportRowBuilder.Pending();

        Assert.Throws<DomainException>(() => row.MarkSucceeded(ProcessedAt, Clock));
    }

    // --- MarkFailed ---

    [Test]
    public void MarkFailed_WhenProcessing_TransitionsAndRaisesEvent()
    {
        var row = ImportRowBuilder.Processing();

        row.MarkFailed("gRPC NOT_FOUND", ProcessedAt, Clock);

        Assert.Multiple(() =>
        {
            Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Failed));
            Assert.That(row.ErrorMessage, Is.EqualTo("gRPC NOT_FOUND"));
            Assert.That(row.ProcessedAt, Is.EqualTo(ProcessedAt));
        });

        Assert.That(row.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(row.DomainEvents[0], Is.InstanceOf<ImportRowFailed>());
    }

    [Test]
    public void MarkFailed_WhenNotProcessing_ThrowsDomainException()
    {
        var row = ImportRowBuilder.Pending();

        Assert.Throws<DomainException>(() => row.MarkFailed("error", ProcessedAt, Clock));
    }

    // --- ResetForRetry ---

    [Test]
    public void ResetForRetry_WhenFailed_ResetsToPendingAndRaisesEvent()
    {
        var row = ImportRowBuilder.Failed();

        row.ResetForRetry(Clock);

        Assert.Multiple(() =>
        {
            Assert.That(row.Status, Is.EqualTo(ImportRowStatus.Pending));
            Assert.That(row.ErrorMessage, Is.Null);
            Assert.That(row.ProcessedAt, Is.Null);
        });

        Assert.That(row.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(row.DomainEvents[0], Is.InstanceOf<ImportRowRetried>());
    }

    [Test]
    public void ResetForRetry_WhenNotFailed_ThrowsDomainException()
    {
        var row = ImportRowBuilder.Pending();

        Assert.Throws<DomainException>(() => row.ResetForRetry(Clock));
    }

    [Test]
    public void ResetForRetry_WhenSucceeded_ThrowsDomainException()
    {
        var row = ImportRowBuilder.Processing();
        row.MarkSucceeded(ProcessedAt, Clock);
        row.ClearDomainEvents();

        Assert.Throws<DomainException>(() => row.ResetForRetry(Clock));
    }

    // --- Value objects ---

    [Test]
    public void ImportRowId_New_IsUnique()
    {
        var a = ImportRowId.New();
        var b = ImportRowId.New();

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void ImportRowId_From_PreservesValue()
    {
        var guid = Guid.NewGuid();
        var id = ImportRowId.From(guid);

        Assert.That(id.Value, Is.EqualTo(guid));
    }
}
