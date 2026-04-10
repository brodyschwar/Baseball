using ImportService.Domain.Enums;
using ImportService.Domain.Events;
using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.ImportJob;

public sealed class ImportJob : AggregateRoot<ImportJobId>
{
    public string FileName { get; private set; }
    public EntityType EntityType { get; private set; }
    public ImportSource Source { get; private set; }
    public ImportJobStatus Status { get; private set; }
    public bool AllOrNothing { get; private set; }
    public int TotalRows { get; private set; }
    public int SucceededRows { get; private set; }
    public int FailedRows { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private ImportJob(ImportJobId id) : base(id)
    {
        FileName = string.Empty;
    }

    /// <summary>
    /// Creates a new import job and raises <see cref="ImportJobCreated"/>.
    /// </summary>
    public static ImportJob Create(
        string fileName,
        EntityType entityType,
        ImportSource source,
        int totalRows,
        bool allOrNothing,
        TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException(ImportJobDomainErrors.FileNameRequired);
        if (totalRows <= 0)
            throw new DomainException(ImportJobDomainErrors.TotalRowsMustBePositive);

        var now = timeProvider.GetUtcNow();
        var job = new ImportJob(ImportJobId.New())
        {
            FileName = fileName,
            EntityType = entityType,
            Source = source,
            Status = ImportJobStatus.Pending,
            AllOrNothing = allOrNothing,
            TotalRows = totalRows,
            SucceededRows = 0,
            FailedRows = 0,
            CreatedAt = now,
            CompletedAt = null,
        };

        job.Raise(new ImportJobCreated(job.Id, fileName, entityType, source, totalRows, allOrNothing, now));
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
        ImportJobStatus status,
        bool allOrNothing,
        int totalRows,
        int succeededRows,
        int failedRows,
        DateTimeOffset createdAt,
        DateTimeOffset? completedAt)
    {
        return new ImportJob(id)
        {
            FileName = fileName,
            EntityType = entityType,
            Source = source,
            Status = status,
            AllOrNothing = allOrNothing,
            TotalRows = totalRows,
            SucceededRows = succeededRows,
            FailedRows = failedRows,
            CreatedAt = createdAt,
            CompletedAt = completedAt,
        };
    }

    /// <summary>
    /// Transitions <c>Pending → Validating</c>. Only valid when <see cref="AllOrNothing"/> is true.
    /// </summary>
    public void MarkValidating()
    {
        if (!AllOrNothing)
            throw new DomainException(ImportJobDomainErrors.MarkValidatingRequiresAllOrNothing);
        if (Status != ImportJobStatus.Pending)
            throw new DomainException(ImportJobDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportJobStatus.Validating)));

        Status = ImportJobStatus.Validating;
    }

    /// <summary>
    /// Transitions <c>Validating → ValidationFailed</c>. Terminal — no rows were imported.
    /// </summary>
    public void MarkValidationFailed(TimeProvider timeProvider)
    {
        if (Status != ImportJobStatus.Validating)
            throw new DomainException(ImportJobDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportJobStatus.ValidationFailed)));

        var now = timeProvider.GetUtcNow();
        Status = ImportJobStatus.ValidationFailed;
        CompletedAt = now;

        Raise(new ImportJobValidationFailed(Id, FailedRows, now));
    }

    /// <summary>
    /// Transitions <c>Pending → Processing</c> (non-all-or-nothing) or
    /// <c>Validating → Processing</c> (after a clean validation pass). Idempotent if already Processing.
    /// </summary>
    public void MarkProcessing()
    {
        if (Status == ImportJobStatus.Processing)
            return;

        if (Status != ImportJobStatus.Pending && Status != ImportJobStatus.Validating)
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
            throw new DomainException("No failed rows to decrement; cannot record a retry.");

        FailedRows--;

        if (Status == ImportJobStatus.Failed)
        {
            Status = ImportJobStatus.Processing;
            CompletedAt = null;
        }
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
