using ImportService.Domain.Enums;
using ImportService.Domain.Events;
using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.ImportJob;

public sealed class ImportJob : AggregateRoot<ImportJobId>
{
    public string FileName { get; private set; }
    public EntityType EntityType { get; private set; }
    public ImportSource Source { get; private set; }
    public ConflictMode ConflictMode { get; private set; }
    public FailureMode FailureMode { get; private set; }
    public ImportJobStatus Status { get; private set; }
    public bool AllOrNothing { get; private set; }
    public int TotalRows { get; private set; }
    public int SucceededRows { get; private set; }
    public int FailedRows { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private ImportJob(
        ImportJobId id,
        string fileName,
        EntityType entityType,
        ImportSource source,
        ConflictMode conflictMode,
        FailureMode failureMode,
        ImportJobStatus status,
        bool allOrNothing,
        int totalRows,
        int succeededRows,
        int failedRows,
        DateTimeOffset createdAt,
        DateTimeOffset? completedAt) : base(id)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException(ImportJobDomainErrors.FileNameRequired);
        if (totalRows <= 0)
            throw new DomainException(ImportJobDomainErrors.TotalRowsMustBePositive);
        if (succeededRows + failedRows > totalRows)
            throw new DomainException(ImportJobDomainErrors.RowCountExceedsTotal);

        FileName = fileName;
        EntityType = entityType;
        Source = source;
        ConflictMode = conflictMode;
        FailureMode = failureMode;
        Status = status;
        AllOrNothing = allOrNothing;
        TotalRows = totalRows;
        SucceededRows = succeededRows;
        FailedRows = failedRows;
        CreatedAt = createdAt;
        CompletedAt = completedAt;
    }

    /// <summary>
    /// Creates a new import job and raises <see cref="ImportJobCreated"/>.
    /// </summary>
    public static ImportJob Create(
        string fileName,
        EntityType entityType,
        ImportSource source,
        int totalRows,
        ConflictMode conflictMode,
        FailureMode failureMode,
        bool allOrNothing,
        TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        var job = new ImportJob(
            ImportJobId.New(),
            fileName, entityType, source,
            conflictMode, failureMode,
            ImportJobStatus.Pending, allOrNothing,
            totalRows, 0, 0,
            now, null);

        job.Raise(new ImportJobCreated(job.Id, fileName, entityType, source, conflictMode, failureMode, totalRows, allOrNothing, now));
        return job;
    }

    /// <summary>
    /// Rehydrates an import job from persistence without raising events.
    /// </summary>
    public static ImportJob Rehydrate(
        ImportJobId id,
        string fileName,
        EntityType entityType,
        ImportSource source,
        ConflictMode conflictMode,
        FailureMode failureMode,
        ImportJobStatus status,
        bool allOrNothing,
        int totalRows,
        int succeededRows,
        int failedRows,
        DateTimeOffset createdAt,
        DateTimeOffset? completedAt)
    {
        return new ImportJob(
            id,
            fileName, entityType, source,
            conflictMode, failureMode,
            status, allOrNothing,
            totalRows, succeededRows, failedRows,
            createdAt, completedAt);
    }

    /// <summary>
    /// Transitions <c>Pending → Resolving</c>. Only valid when <see cref="AllOrNothing"/> is true.
    /// </summary>
    public void MarkResolving()
    {
        if (!AllOrNothing)
            throw new DomainException(ImportJobDomainErrors.MarkResolvingRequiresAllOrNothing);
        if (Status != ImportJobStatus.Pending)
            throw new DomainException(ImportJobDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportJobStatus.Resolving)));

        Status = ImportJobStatus.Resolving;
    }

    /// <summary>
    /// Transitions <c>Resolving → ResolutionFailed</c>. Terminal — no rows were imported.
    /// </summary>
    public void MarkResolutionFailed(TimeProvider timeProvider)
    {
        if (Status != ImportJobStatus.Resolving)
            throw new DomainException(ImportJobDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportJobStatus.ResolutionFailed)));

        var now = timeProvider.GetUtcNow();
        Status = ImportJobStatus.ResolutionFailed;
        CompletedAt = now;

        Raise(new ImportJobResolutionFailed(Id, FailedRows, now));
    }

    /// <summary>
    /// Transitions <c>Pending → Processing</c> (non-all-or-nothing) or
    /// <c>Resolving → Processing</c> (after a clean resolution pass). Idempotent if already Processing.
    /// </summary>
    public void MarkProcessing()
    {
        if (Status == ImportJobStatus.Processing)
            return;

        if (Status != ImportJobStatus.Pending && Status != ImportJobStatus.Resolving)
            throw new DomainException(ImportJobDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportJobStatus.Processing)));

        Status = ImportJobStatus.Processing;
    }

    /// <summary>
    /// Decrements <see cref="FailedRows"/> when a row is reset for retry.
    /// If the job was in <c>Failed</c> status, re-opens it to <c>Processing</c> and clears <see cref="CompletedAt"/>.
    /// </summary>
    public void RecordRowRetried()
    {
        if (FailedRows <= 0)
            throw new DomainException(ImportJobDomainErrors.NoFailedRowsToDecrement);

        FailedRows--;

        if (Status == ImportJobStatus.Failed)
        {
            Status = ImportJobStatus.Processing;
            CompletedAt = null;
        }
    }

    /// <summary>
    /// Immediately transitions <c>Processing → Failed</c> for a <see cref="FailureMode.StopOnFirstFailure"/> abort.
    /// Remaining rows are left <c>Pending</c> — their counts are not reflected here.
    /// </summary>
    public void MarkFailed(TimeProvider timeProvider)
    {
        if (Status != ImportJobStatus.Processing)
            throw new DomainException(ImportJobDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportJobStatus.Failed)));

        var now = timeProvider.GetUtcNow();
        Status = ImportJobStatus.Failed;
        CompletedAt = now;

        Raise(new ImportJobFailed(Id, SucceededRows, FailedRows, now, now));
    }

    /// <summary>
    /// Records the outcome of one row. Increments the appropriate counter and auto-transitions
    /// to <c>Completed</c> or <c>Failed</c> when all rows have been accounted for.
    /// </summary>
    public void RecordRowOutcome(bool succeeded, TimeProvider timeProvider)
    {
        if (SucceededRows + FailedRows >= TotalRows)
            throw new DomainException(ImportJobDomainErrors.RowCountExceedsTotal);

        if (succeeded)
            SucceededRows++;
        else
            FailedRows++;

        if (SucceededRows + FailedRows < TotalRows)
            return;

        var now = timeProvider.GetUtcNow();
        CompletedAt = now;

        if (FailedRows == 0)
        {
            Status = ImportJobStatus.Completed;
            Raise(new ImportJobCompleted(Id, SucceededRows, now, now));
        }
        else
        {
            Status = ImportJobStatus.Failed;
            Raise(new ImportJobFailed(Id, SucceededRows, FailedRows, now, now));
        }
    }
}
