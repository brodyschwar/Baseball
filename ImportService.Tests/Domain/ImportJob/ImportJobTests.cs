using ImportService.Domain;
using ImportService.Domain.Enums;
using ImportService.Domain.Events;
using ImportService.Domain.ImportJob;
using ImportService.Tests.Builders;
using Microsoft.Extensions.Time.Testing;

namespace ImportService.Tests.Domain.ImportJob;

[TestFixture]
public class ImportJobTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 4, 1, 10, 0, 0, TimeSpan.Zero));

    // --- Create ---

    [Test]
    public void Create_WhenValid_SetsFieldsAndRaisesEvent()
    {
        var job = global::ImportService.Domain.ImportJob.ImportJob.Create(
            "leagues.csv", EntityType.League, ImportSource.Retrosheet,
            totalRows: 5, ConflictMode.SkipExisting, FailureMode.ContinueOnError,
            allOrNothing: false, Clock);

        Assert.Multiple(() =>
        {
            Assert.That(job.FileName, Is.EqualTo("leagues.csv"));
            Assert.That(job.EntityType, Is.EqualTo(EntityType.League));
            Assert.That(job.Source, Is.EqualTo(ImportSource.Retrosheet));
            Assert.That(job.ConflictMode, Is.EqualTo(ConflictMode.SkipExisting));
            Assert.That(job.FailureMode, Is.EqualTo(FailureMode.ContinueOnError));
            Assert.That(job.TotalRows, Is.EqualTo(5));
            Assert.That(job.AllOrNothing, Is.False);
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Pending));
            Assert.That(job.SucceededRows, Is.Zero);
            Assert.That(job.FailedRows, Is.Zero);
            Assert.That(job.CompletedAt, Is.Null);
        });

        Assert.That(job.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(job.DomainEvents[0], Is.InstanceOf<ImportJobCreated>());
        var evt = (ImportJobCreated)job.DomainEvents[0];
        Assert.That(evt.ImportJobId, Is.EqualTo(job.Id));
        Assert.That(evt.TotalRows, Is.EqualTo(5));
        Assert.That(evt.ConflictMode, Is.EqualTo(ConflictMode.SkipExisting));
        Assert.That(evt.FailureMode, Is.EqualTo(FailureMode.ContinueOnError));
    }

    [Test]
    public void Create_WhenFileNameEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            global::ImportService.Domain.ImportJob.ImportJob.Create(
                "", EntityType.League, ImportSource.Retrosheet, 1,
                ConflictMode.SkipExisting, FailureMode.ContinueOnError, false, Clock));
    }

    [Test]
    public void Create_WhenTotalRowsZero_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            global::ImportService.Domain.ImportJob.ImportJob.Create(
                "leagues.csv", EntityType.League, ImportSource.Retrosheet, 0,
                ConflictMode.SkipExisting, FailureMode.ContinueOnError, false, Clock));
    }

    [Test]
    public void Create_WhenTotalRowsNegative_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            global::ImportService.Domain.ImportJob.ImportJob.Create(
                "leagues.csv", EntityType.League, ImportSource.Retrosheet, -1,
                ConflictMode.SkipExisting, FailureMode.ContinueOnError, false, Clock));
    }

    // --- MarkResolving ---

    [Test]
    public void MarkResolving_WhenAllOrNothingAndPending_TransitionsToResolving()
    {
        var job = ImportJobBuilder.AllOrNothingPending();

        job.MarkResolving();

        Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Resolving));
    }

    [Test]
    public void MarkResolving_WhenNotAllOrNothing_ThrowsDomainException()
    {
        var job = ImportJobBuilder.Pending(allOrNothing: false);

        Assert.Throws<DomainException>(() => job.MarkResolving());
    }

    [Test]
    public void MarkResolving_WhenAlreadyProcessing_ThrowsDomainException()
    {
        var job = ImportJobBuilder.AllOrNothingPending();
        job.MarkResolving();
        job.MarkProcessing();

        Assert.Throws<DomainException>(() => job.MarkResolving());
    }

    // --- MarkResolutionFailed ---

    [Test]
    public void MarkResolutionFailed_WhenResolving_TransitionsAndRaisesEvent()
    {
        var job = ImportJobBuilder.AllOrNothingPending();
        job.MarkResolving();
        job.ClearDomainEvents();

        job.MarkResolutionFailed(Clock);

        Assert.Multiple(() =>
        {
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.ResolutionFailed));
            Assert.That(job.CompletedAt, Is.Not.Null);
        });

        Assert.That(job.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(job.DomainEvents[0], Is.InstanceOf<ImportJobResolutionFailed>());
    }

    [Test]
    public void MarkResolutionFailed_WhenNotResolving_ThrowsDomainException()
    {
        var job = ImportJobBuilder.Pending();

        Assert.Throws<DomainException>(() => job.MarkResolutionFailed(Clock));
    }

    // --- MarkProcessing ---

    [Test]
    public void MarkProcessing_WhenPending_TransitionsToProcessing()
    {
        var job = ImportJobBuilder.Pending();

        job.MarkProcessing();

        Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Processing));
    }

    [Test]
    public void MarkProcessing_WhenResolving_TransitionsToProcessing()
    {
        var job = ImportJobBuilder.AllOrNothingPending();
        job.MarkResolving();

        job.MarkProcessing();

        Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Processing));
    }

    [Test]
    public void MarkProcessing_WhenAlreadyProcessing_IsIdempotent()
    {
        var job = ImportJobBuilder.Processing();

        Assert.DoesNotThrow(() => job.MarkProcessing());
        Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Processing));
    }

    [Test]
    public void MarkProcessing_WhenCompleted_ThrowsDomainException()
    {
        var job = ImportJobBuilder.Processing(totalRows: 1);
        job.RecordRowOutcome(succeeded: true, Clock);

        Assert.Throws<DomainException>(() => job.MarkProcessing());
    }

    // --- RecordRowOutcome ---

    [Test]
    public void RecordRowOutcome_WhenAllSucceed_TransitionsToCompleted()
    {
        var job = ImportJobBuilder.Processing(totalRows: 2);
        job.ClearDomainEvents();

        job.RecordRowOutcome(succeeded: true, Clock);
        job.RecordRowOutcome(succeeded: true, Clock);

        Assert.Multiple(() =>
        {
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Completed));
            Assert.That(job.SucceededRows, Is.EqualTo(2));
            Assert.That(job.FailedRows, Is.Zero);
            Assert.That(job.CompletedAt, Is.Not.Null);
        });

        Assert.That(job.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(job.DomainEvents[0], Is.InstanceOf<ImportJobCompleted>());
    }

    [Test]
    public void RecordRowOutcome_WhenAnyFail_TransitionsToFailed()
    {
        var job = ImportJobBuilder.Processing(totalRows: 2);
        job.ClearDomainEvents();

        job.RecordRowOutcome(succeeded: true, Clock);
        job.RecordRowOutcome(succeeded: false, Clock);

        Assert.Multiple(() =>
        {
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Failed));
            Assert.That(job.SucceededRows, Is.EqualTo(1));
            Assert.That(job.FailedRows, Is.EqualTo(1));
            Assert.That(job.CompletedAt, Is.Not.Null);
        });

        Assert.That(job.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(job.DomainEvents[0], Is.InstanceOf<ImportJobFailed>());
    }

    [Test]
    public void RecordRowOutcome_WhileRowsRemaining_DoesNotTransition()
    {
        var job = ImportJobBuilder.Processing(totalRows: 3);

        job.RecordRowOutcome(succeeded: true, Clock);
        job.RecordRowOutcome(succeeded: false, Clock);

        Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Processing));
        Assert.That(job.CompletedAt, Is.Null);
    }

    [Test]
    public void RecordRowOutcome_WhenCountAlreadyFull_ThrowsDomainException()
    {
        var job = ImportJobBuilder.Processing(totalRows: 1);
        job.RecordRowOutcome(succeeded: true, Clock);

        Assert.Throws<DomainException>(() => job.RecordRowOutcome(succeeded: true, Clock));
    }

    // --- RecordRowRetried ---

    [Test]
    public void RecordRowRetried_WhenFailed_DecrementsAndReopensToProcessing()
    {
        var job = ImportJobBuilder.Processing(totalRows: 2);
        job.RecordRowOutcome(succeeded: true, Clock);
        job.RecordRowOutcome(succeeded: false, Clock); // → Failed
        Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Failed));

        job.RecordRowRetried();

        Assert.Multiple(() =>
        {
            Assert.That(job.FailedRows, Is.Zero);
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Processing));
            Assert.That(job.CompletedAt, Is.Null);
        });
    }

    [Test]
    public void RecordRowRetried_WhenProcessingWithFailedRows_DecrementsWithoutStatusChange()
    {
        var job = ImportJobBuilder.Processing(totalRows: 3);
        job.RecordRowOutcome(succeeded: false, Clock);
        // Still Processing (not all rows accounted for)
        Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Processing));

        job.RecordRowRetried();

        Assert.Multiple(() =>
        {
            Assert.That(job.FailedRows, Is.Zero);
            Assert.That(job.Status, Is.EqualTo(ImportJobStatus.Processing));
        });
    }

    [Test]
    public void RecordRowRetried_WhenNoFailedRows_ThrowsDomainException()
    {
        var job = ImportJobBuilder.Processing(totalRows: 2);
        job.RecordRowOutcome(succeeded: true, Clock);

        Assert.Throws<DomainException>(() => job.RecordRowRetried());
    }
}
