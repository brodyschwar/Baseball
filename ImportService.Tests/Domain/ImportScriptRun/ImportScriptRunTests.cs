using ImportService.Domain;
using ImportService.Domain.Enums;
using ImportService.Domain.Events;
using ImportService.Domain.ImportScriptRun;
using ImportService.Domain.ValueObjects;
using ImportService.Tests.Builders;
using Microsoft.Extensions.Time.Testing;

namespace ImportService.Tests.Domain.ImportScriptRun;

[TestFixture]
public class ImportScriptRunTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 4, 1, 10, 0, 0, TimeSpan.Zero));

    // --- Create ---

    [Test]
    public void Create_WhenValid_SetsFieldsAndRaisesEvent()
    {
        var run = global::ImportService.Domain.ImportScriptRun.ImportScriptRun.Create(
            "mlb-stadiums", "MLB Stadiums", """{"year":"2024"}""",
            ConflictMode.SkipExisting, FailureMode.ContinueOnError, Clock);

        Assert.Multiple(() =>
        {
            Assert.That(run.ScriptId, Is.EqualTo("mlb-stadiums"));
            Assert.That(run.ScriptName, Is.EqualTo("MLB Stadiums"));
            Assert.That(run.ParametersJson, Is.EqualTo("""{"year":"2024"}"""));
            Assert.That(run.ConflictMode, Is.EqualTo(ConflictMode.SkipExisting));
            Assert.That(run.FailureMode, Is.EqualTo(FailureMode.ContinueOnError));
            Assert.That(run.Status, Is.EqualTo(ImportScriptRunStatus.Pending));
            Assert.That(run.TotalItems, Is.Null);
            Assert.That(run.ProcessedItems, Is.Zero);
            Assert.That(run.SucceededItems, Is.Zero);
            Assert.That(run.FailedItems, Is.Zero);
            Assert.That(run.CurrentStepIndex, Is.EqualTo(-1));
            Assert.That(run.StepResults, Is.Empty);
            Assert.That(run.StartedAt, Is.Null);
            Assert.That(run.CompletedAt, Is.Null);
        });

        Assert.That(run.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(run.DomainEvents[0], Is.InstanceOf<ImportScriptRunCreated>());
        var evt = (ImportScriptRunCreated)run.DomainEvents[0];
        Assert.That(evt.RunId, Is.EqualTo(run.Id));
        Assert.That(evt.ScriptId, Is.EqualTo("mlb-stadiums"));
        Assert.That(evt.ConflictMode, Is.EqualTo(ConflictMode.SkipExisting));
    }

    [Test]
    public void Create_WhenScriptIdEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            global::ImportService.Domain.ImportScriptRun.ImportScriptRun.Create(
                "", "MLB Stadiums", "{}", ConflictMode.SkipExisting, FailureMode.ContinueOnError, Clock));
    }

    [Test]
    public void Create_WhenScriptNameEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            global::ImportService.Domain.ImportScriptRun.ImportScriptRun.Create(
                "mlb-stadiums", "", "{}", ConflictMode.SkipExisting, FailureMode.ContinueOnError, Clock));
    }

    [Test]
    public void Create_WhenParametersJsonNull_DefaultsToEmptyObject()
    {
        var run = global::ImportService.Domain.ImportScriptRun.ImportScriptRun.Create(
            "mlb-stadiums", "MLB Stadiums", null!,
            ConflictMode.SkipExisting, FailureMode.ContinueOnError, Clock);

        Assert.That(run.ParametersJson, Is.EqualTo("{}"));
    }

    // --- MarkStarted ---

    [Test]
    public void MarkStarted_WhenPending_TransitionsToRunningAndRaisesEvent()
    {
        var run = ImportScriptRunBuilder.Pending();

        run.MarkStarted(Clock);

        Assert.Multiple(() =>
        {
            Assert.That(run.Status, Is.EqualTo(ImportScriptRunStatus.Running));
            Assert.That(run.StartedAt, Is.Not.Null);
        });

        Assert.That(run.DomainEvents.OfType<ImportScriptRunStarted>(), Has.Exactly(1).Items);
    }

    [Test]
    public void MarkStarted_WhenNotPending_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Running();

        Assert.Throws<DomainException>(() => run.MarkStarted(Clock));
    }

    // --- BeginStep ---

    [Test]
    public void BeginStep_WhenRunning_AppendsStepResultAndAdvancesIndex()
    {
        var run = ImportScriptRunBuilder.Running();

        run.BeginStep(0, "FetchStadiumsStep", Clock.GetUtcNow());

        Assert.Multiple(() =>
        {
            Assert.That(run.CurrentStepIndex, Is.EqualTo(0));
            Assert.That(run.StepResults, Has.Count.EqualTo(1));
            Assert.That(run.StepResults[0].StepName, Is.EqualTo("FetchStadiumsStep"));
            Assert.That(run.StepResults[0].Status, Is.EqualTo(StepStatus.Running));
            Assert.That(run.StepResults[0].StepIndex, Is.EqualTo(0));
        });
    }

    [Test]
    public void BeginStep_WhenNotRunning_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Pending();

        Assert.Throws<DomainException>(() => run.BeginStep(0, "Step", Clock.GetUtcNow()));
    }

    // --- SetTotalItems ---

    [Test]
    public void SetTotalItems_WhenFirstSet_SetsValue()
    {
        var run = ImportScriptRunBuilder.Running();

        run.SetTotalItems(100);

        Assert.That(run.TotalItems, Is.EqualTo(100));
    }

    [Test]
    public void SetTotalItems_WhenIncreasing_UpdatesValue()
    {
        var run = ImportScriptRunBuilder.Running();
        run.SetTotalItems(50);

        run.SetTotalItems(150);

        Assert.That(run.TotalItems, Is.EqualTo(150));
    }

    [Test]
    public void SetTotalItems_WhenDecreasing_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Running();
        run.SetTotalItems(100);

        Assert.Throws<DomainException>(() => run.SetTotalItems(50));
    }

    // --- RecordItemOutcome ---

    [Test]
    public void RecordItemOutcome_Succeeded_IncrementsCounters()
    {
        var run = ImportScriptRunBuilder.Running();
        run.SetTotalItems(3);

        run.RecordItemOutcome(succeeded: true);
        run.RecordItemOutcome(succeeded: true);
        run.RecordItemOutcome(succeeded: false);

        Assert.Multiple(() =>
        {
            Assert.That(run.ProcessedItems, Is.EqualTo(3));
            Assert.That(run.SucceededItems, Is.EqualTo(2));
            Assert.That(run.FailedItems, Is.EqualTo(1));
        });
    }

    [Test]
    public void RecordItemOutcome_UpdatesCurrentStepCounters()
    {
        var run = ImportScriptRunBuilder.Running();
        run.BeginStep(0, "FetchStadiumsStep", Clock.GetUtcNow());
        run.SetTotalItems(2);

        run.RecordItemOutcome(succeeded: true);
        run.RecordItemOutcome(succeeded: false);

        var step = run.StepResults[0];
        Assert.Multiple(() =>
        {
            Assert.That(step.ItemsProduced, Is.EqualTo(2));
            Assert.That(step.Succeeded, Is.EqualTo(1));
            Assert.That(step.Failed, Is.EqualTo(1));
        });
    }

    [Test]
    public void RecordItemOutcome_WhenExceedsTotal_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Running();
        run.SetTotalItems(1);
        run.RecordItemOutcome(succeeded: true);

        Assert.Throws<DomainException>(() => run.RecordItemOutcome(succeeded: true));
    }

    // --- CompleteStep ---

    [Test]
    public void CompleteStep_WhenStepIsRunning_UpdatesToTerminalStatus()
    {
        var run = ImportScriptRunBuilder.Running();
        var startedAt = Clock.GetUtcNow();
        run.BeginStep(0, "FetchStadiumsStep", startedAt);

        var completedAt = startedAt.AddSeconds(5);
        run.CompleteStep(0, completedAt, StepStatus.Completed);

        var step = run.StepResults[0];
        Assert.Multiple(() =>
        {
            Assert.That(step.Status, Is.EqualTo(StepStatus.Completed));
            Assert.That(step.CompletedAt, Is.EqualTo(completedAt));
            Assert.That(step.ErrorMessage, Is.Null);
        });
    }

    [Test]
    public void CompleteStep_WithErrorMessage_StoresError()
    {
        var run = ImportScriptRunBuilder.Running();
        run.BeginStep(0, "FetchStadiumsStep", Clock.GetUtcNow());

        run.CompleteStep(0, Clock.GetUtcNow().AddSeconds(1), StepStatus.Failed, "API timeout");

        Assert.That(run.StepResults[0].ErrorMessage, Is.EqualTo("API timeout"));
    }

    [Test]
    public void CompleteStep_WhenStepNotFound_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Running();

        Assert.Throws<DomainException>(() => run.CompleteStep(99, Clock.GetUtcNow(), StepStatus.Completed));
    }

    // --- MarkCompleted ---

    [Test]
    public void MarkCompleted_WhenRunning_TransitionsAndRaisesEvent()
    {
        var run = ImportScriptRunBuilder.Running();
        run.SetTotalItems(2);
        run.RecordItemOutcome(succeeded: true);
        run.RecordItemOutcome(succeeded: false);
        run.ClearDomainEvents();

        run.MarkCompleted(Clock);

        Assert.Multiple(() =>
        {
            Assert.That(run.Status, Is.EqualTo(ImportScriptRunStatus.Completed));
            Assert.That(run.CompletedAt, Is.Not.Null);
        });

        Assert.That(run.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(run.DomainEvents[0], Is.InstanceOf<ImportScriptRunCompleted>());
        var evt = (ImportScriptRunCompleted)run.DomainEvents[0];
        Assert.That(evt.SucceededItems, Is.EqualTo(1));
        Assert.That(evt.FailedItems, Is.EqualTo(1));
    }

    [Test]
    public void MarkCompleted_WhenNotRunning_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Pending();

        Assert.Throws<DomainException>(() => run.MarkCompleted(Clock));
    }

    // --- MarkFailed ---

    [Test]
    public void MarkFailed_WhenRunning_TransitionsAndRaisesEvent()
    {
        var run = ImportScriptRunBuilder.Running();
        run.ClearDomainEvents();

        run.MarkFailed("Step 'FetchPitchDataStep' threw: API 503", Clock);

        Assert.Multiple(() =>
        {
            Assert.That(run.Status, Is.EqualTo(ImportScriptRunStatus.Failed));
            Assert.That(run.ErrorMessage, Is.EqualTo("Step 'FetchPitchDataStep' threw: API 503"));
            Assert.That(run.CompletedAt, Is.Not.Null);
        });

        Assert.That(run.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(run.DomainEvents[0], Is.InstanceOf<ImportScriptRunFailed>());
    }

    [Test]
    public void MarkFailed_WhenErrorMessageEmpty_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Running();

        Assert.Throws<DomainException>(() => run.MarkFailed("", Clock));
    }

    [Test]
    public void MarkFailed_WhenNotRunning_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Pending();

        Assert.Throws<DomainException>(() => run.MarkFailed("error", Clock));
    }

    // --- MarkCancelled ---

    [Test]
    public void MarkCancelled_WhenRunning_TransitionsAndRaisesEvent()
    {
        var run = ImportScriptRunBuilder.Running();
        run.ClearDomainEvents();

        run.MarkCancelled(Clock);

        Assert.Multiple(() =>
        {
            Assert.That(run.Status, Is.EqualTo(ImportScriptRunStatus.Cancelled));
            Assert.That(run.CompletedAt, Is.Not.Null);
        });

        Assert.That(run.DomainEvents, Has.Count.EqualTo(1));
        Assert.That(run.DomainEvents[0], Is.InstanceOf<ImportScriptRunCancelled>());
    }

    [Test]
    public void MarkCancelled_WhenNotRunning_ThrowsDomainException()
    {
        var run = ImportScriptRunBuilder.Pending();

        Assert.Throws<DomainException>(() => run.MarkCancelled(Clock));
    }

    // --- ImportScriptRunId ---

    [Test]
    public void ImportScriptRunId_New_IsUnique()
    {
        var a = ImportScriptRunId.New();
        var b = ImportScriptRunId.New();

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void ImportScriptRunId_From_PreservesValue()
    {
        var guid = Guid.NewGuid();
        var id = ImportScriptRunId.From(guid);

        Assert.That(id.Value, Is.EqualTo(guid));
    }
}
