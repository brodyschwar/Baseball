using System.Diagnostics;
using ImportService.Domain.Enums;
using ImportService.Domain.Events;
using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.ImportScriptRun;

public sealed class ImportScriptRun : AggregateRoot<ImportScriptRunId>
{
    private readonly List<StepRunResult> _stepResults = [];

    public string ScriptId { get; private set; }
    public string ScriptName { get; private set; }

    /// <summary>
    /// Run parameters serialized as JSON. The domain does not interpret the contents.
    /// </summary>
    public string ParametersJson { get; private set; }

    public ConflictMode ConflictMode { get; private set; }
    public FailureMode FailureMode { get; private set; }
    public ImportScriptRunStatus Status { get; private set; }

    /// <summary>
    /// Total expected items. <c>null</c> until the first step determines scope.
    /// May be updated by later steps via <see cref="SetTotalItems"/>.
    /// </summary>
    public int? TotalItems { get; private set; }

    public int ProcessedItems { get; private set; }
    public int SucceededItems { get; private set; }
    public int FailedItems { get; private set; }

    /// <summary>Zero-based index of the currently executing step. <c>-1</c> = not started.</summary>
    public int CurrentStepIndex { get; private set; }

    public IReadOnlyList<StepRunResult> StepResults => _stepResults.AsReadOnly();
    public string? ErrorMessage { get; private set; }
    public string? Summary { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? ItemsClearedAt { get; private set; }

    private ImportScriptRun(
        ImportScriptRunId id,
        string scriptId,
        string scriptName,
        string? parametersJson,
        ConflictMode conflictMode,
        FailureMode failureMode,
        ImportScriptRunStatus status,
        int? totalItems,
        int processedItems,
        int succeededItems,
        int failedItems,
        int currentStepIndex,
        string? errorMessage,
        string? summary,
        DateTimeOffset createdAt,
        DateTimeOffset? startedAt,
        DateTimeOffset? completedAt,
        DateTimeOffset? itemsClearedAt) : base(id)
    {
        if (string.IsNullOrWhiteSpace(scriptId))
            throw new DomainException(ImportScriptRunDomainErrors.ScriptIdRequired);
        if (string.IsNullOrWhiteSpace(scriptName))
            throw new DomainException(ImportScriptRunDomainErrors.ScriptNameRequired);
        if (succeededItems + failedItems > processedItems)
            throw new DomainException(ImportScriptRunDomainErrors.ItemCountersMismatch);

        ScriptId = scriptId;
        ScriptName = scriptName;
        ParametersJson = parametersJson ?? "{}";
        ConflictMode = conflictMode;
        FailureMode = failureMode;
        Status = status;
        TotalItems = totalItems;
        ProcessedItems = processedItems;
        SucceededItems = succeededItems;
        FailedItems = failedItems;
        CurrentStepIndex = currentStepIndex;
        ErrorMessage = errorMessage;
        Summary = summary;
        CreatedAt = createdAt;
        StartedAt = startedAt;
        CompletedAt = completedAt;
        ItemsClearedAt = itemsClearedAt;
    }

    /// <summary>
    /// Creates a new pending script run and raises <see cref="ImportScriptRunCreated"/>.
    /// </summary>
    public static ImportScriptRun Create(
        string scriptId,
        string scriptName,
        string parametersJson,
        ConflictMode conflictMode,
        FailureMode failureMode,
        TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        var run = new ImportScriptRun(
            ImportScriptRunId.New(),
            scriptId, scriptName, parametersJson,
            conflictMode, failureMode,
            ImportScriptRunStatus.Pending,
            null, 0, 0, 0, -1,
            null, null, now, null, null, null);

        run.Raise(new ImportScriptRunCreated(run.Id, scriptId, scriptName, conflictMode, failureMode, now));
        return run;
    }

    /// <summary>
    /// Rehydrates a script run from persistence without raising events.
    /// </summary>
    public static ImportScriptRun Rehydrate(
        ImportScriptRunId id,
        string scriptId,
        string scriptName,
        string? parametersJson,
        ConflictMode conflictMode,
        FailureMode failureMode,
        ImportScriptRunStatus status,
        int? totalItems,
        int processedItems,
        int succeededItems,
        int failedItems,
        int currentStepIndex,
        IEnumerable<StepRunResult> stepResults,
        string? errorMessage,
        string? summary,
        DateTimeOffset createdAt,
        DateTimeOffset? startedAt,
        DateTimeOffset? completedAt,
        DateTimeOffset? itemsClearedAt = null)
    {
        var run = new ImportScriptRun(
            id,
            scriptId, scriptName, parametersJson,
            conflictMode, failureMode,
            status,
            totalItems, processedItems, succeededItems, failedItems,
            currentStepIndex,
            errorMessage, summary, createdAt, startedAt, completedAt, itemsClearedAt);
        run._stepResults.AddRange(stepResults);
        return run;
    }

    /// <summary>Sets the human-readable summary string before run completion or failure.</summary>
    public void SetSummary(string summary)
    {
        Summary = summary;
    }

    /// <summary>Records that item history has been cleared for this run.</summary>
    public void MarkItemsCleared(DateTimeOffset clearedAt)
    {
        ItemsClearedAt = clearedAt;
    }

    /// <summary>
    /// Transitions <c>Pending → Running</c> and raises <see cref="ImportScriptRunStarted"/>.
    /// </summary>
    public void MarkStarted(TimeProvider timeProvider)
    {
        if (Status != ImportScriptRunStatus.Pending)
            throw new DomainException(ImportScriptRunDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportScriptRunStatus.Running)));

        var now = timeProvider.GetUtcNow();
        Status = ImportScriptRunStatus.Running;
        StartedAt = now;

        Raise(new ImportScriptRunStarted(Id, ScriptId, now));
    }

    /// <summary>
    /// Records the start of a step. Advances <see cref="CurrentStepIndex"/> and appends a
    /// <see cref="StepStatus.Running"/> entry to <see cref="StepResults"/>.
    /// </summary>
    public void BeginStep(int stepIndex, string stepName, DateTimeOffset startedAt)
    {
        if (Status != ImportScriptRunStatus.Running)
            throw new DomainException(ImportScriptRunDomainErrors.InvalidStatusTransition(Status.ToString(), "Running (step begin)"));

        CurrentStepIndex = stepIndex;
        _stepResults.Add(new StepRunResult(stepIndex, stepName, startedAt, null, StepStatus.Running, 0, 0, 0, null));
    }

    /// <summary>
    /// Sets or updates <see cref="TotalItems"/>. May only increase — once set, the count cannot
    /// be reduced (items already processed are accounted for).
    /// </summary>
    public void SetTotalItems(int total)
    {
        if (total <= 0)
            throw new DomainException(ImportScriptRunDomainErrors.TotalItemsMustBePositive);
        if (TotalItems.HasValue && total < TotalItems.Value)
            throw new DomainException(ImportScriptRunDomainErrors.TotalItemsCannotDecrease);

        TotalItems = total;
    }

    /// <summary>
    /// Records a single item outcome. Updates counters on the run and on the current step.
    /// </summary>
    public void RecordItemOutcome(bool succeeded)
    {
        if (TotalItems.HasValue && ProcessedItems >= TotalItems.Value)
            throw new DomainException(ImportScriptRunDomainErrors.ItemCountExceedsTotal);

        ProcessedItems++;
        if (succeeded)
            SucceededItems++;
        else
            FailedItems++;

        Debug.Assert(SucceededItems + FailedItems == ProcessedItems,
            "Item counter invariant violated: SucceededItems + FailedItems must equal ProcessedItems.");

        // Update the running step's counters by replacing the entry.
        var idx = _stepResults.FindLastIndex(r => r.Status == StepStatus.Running);
        if (idx >= 0)
        {
            var step = _stepResults[idx];
            _stepResults[idx] = step with
            {
                ItemsProduced = step.ItemsProduced + 1,
                Succeeded = succeeded ? step.Succeeded + 1 : step.Succeeded,
                Failed = !succeeded ? step.Failed + 1 : step.Failed,
            };
        }
    }

    /// <summary>
    /// Finalises a step and replaces its <see cref="StepRunResult"/> entry with the terminal state.
    /// </summary>
    public void CompleteStep(int stepIndex, DateTimeOffset completedAt, StepStatus status, string? errorMessage = null)
    {
        var idx = _stepResults.FindIndex(r => r.StepIndex == stepIndex && r.Status == StepStatus.Running);
        if (idx < 0)
            throw new DomainException(ImportScriptRunDomainErrors.StepNotFound(stepIndex));

        _stepResults[idx] = _stepResults[idx] with
        {
            CompletedAt = completedAt,
            Status = status,
            ErrorMessage = errorMessage,
        };
    }

    /// <summary>
    /// Transitions <c>Running → Completed</c> and raises <see cref="ImportScriptRunCompleted"/>.
    /// </summary>
    public void MarkCompleted(TimeProvider timeProvider)
    {
        if (Status != ImportScriptRunStatus.Running)
            throw new DomainException(ImportScriptRunDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportScriptRunStatus.Completed)));

        var now = timeProvider.GetUtcNow();
        Status = ImportScriptRunStatus.Completed;
        CompletedAt = now;

        Raise(new ImportScriptRunCompleted(Id, ScriptId, SucceededItems, FailedItems, now));
    }

    /// <summary>
    /// Transitions <c>Running → Failed</c> and raises <see cref="ImportScriptRunFailed"/>.
    /// </summary>
    public void MarkFailed(string errorMessage, TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
            throw new DomainException(ImportScriptRunDomainErrors.ErrorMessageRequired);
        if (Status != ImportScriptRunStatus.Running)
            throw new DomainException(ImportScriptRunDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportScriptRunStatus.Failed)));

        var now = timeProvider.GetUtcNow();
        Status = ImportScriptRunStatus.Failed;
        ErrorMessage = errorMessage;
        CompletedAt = now;

        Raise(new ImportScriptRunFailed(Id, ScriptId, errorMessage, now));
    }

    /// <summary>
    /// Transitions <c>Running → Cancelled</c> and raises <see cref="ImportScriptRunCancelled"/>.
    /// </summary>
    public void MarkCancelled(TimeProvider timeProvider)
    {
        if (Status != ImportScriptRunStatus.Running)
            throw new DomainException(ImportScriptRunDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportScriptRunStatus.Cancelled)));

        var now = timeProvider.GetUtcNow();
        Status = ImportScriptRunStatus.Cancelled;
        CompletedAt = now;

        Raise(new ImportScriptRunCancelled(Id, ScriptId, now));
    }
}
