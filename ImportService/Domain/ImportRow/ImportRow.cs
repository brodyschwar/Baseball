using ImportService.Domain.Enums;
using ImportService.Domain.Events;
using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.ImportRow;

public sealed class ImportRow : AggregateRoot<ImportRowId>
{
    public ImportJobId ImportJobId { get; private set; }
    public EntityType EntityType { get; private set; }
    public ImportSource Source { get; private set; }
    public string ExternalId { get; private set; }
    public string RawPayload { get; private set; }

    /// <summary>
    /// Serialized <c>ResolvedAction</c> JSON. Set by <see cref="MarkResolved"/> during the
    /// AllOrNothing resolve pass. <c>null</c> in normal (non-AllOrNothing) mode.
    /// </summary>
    public string? ResolvedAction { get; private set; }

    public ImportRowStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private ImportRow(
        ImportRowId id,
        ImportJobId importJobId,
        EntityType entityType,
        ImportSource source,
        string externalId,
        string rawPayload,
        string? resolvedAction,
        ImportRowStatus status,
        string? errorMessage,
        DateTimeOffset? processedAt,
        DateTimeOffset createdAt) : base(id)
    {
        if (string.IsNullOrWhiteSpace(externalId))
            throw new DomainException(ImportRowDomainErrors.ExternalIdRequired);
        if (string.IsNullOrWhiteSpace(rawPayload))
            throw new DomainException(ImportRowDomainErrors.RawPayloadRequired);

        ImportJobId = importJobId;
        EntityType = entityType;
        Source = source;
        ExternalId = externalId;
        RawPayload = rawPayload;
        ResolvedAction = resolvedAction;
        Status = status;
        ErrorMessage = errorMessage;
        ProcessedAt = processedAt;
        CreatedAt = createdAt;
    }

    /// <summary>
    /// Stages a new import row and raises <see cref="ImportRowStaged"/>.
    /// </summary>
    public static ImportRow Stage(
        ImportJobId importJobId,
        EntityType entityType,
        ImportSource source,
        string externalId,
        string rawPayload,
        TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        var row = new ImportRow(
            ImportRowId.New(),
            importJobId, entityType, source,
            externalId, rawPayload, null,
            ImportRowStatus.Pending, null, null,
            now);

        row.Raise(new ImportRowStaged(row.Id, importJobId, entityType, source, externalId, now));
        return row;
    }

    /// <summary>
    /// Rehydrates an import row from persistence without raising events.
    /// </summary>
    public static ImportRow Rehydrate(
        ImportRowId id,
        ImportJobId importJobId,
        EntityType entityType,
        ImportSource source,
        string externalId,
        string rawPayload,
        string? resolvedAction,
        ImportRowStatus status,
        string? errorMessage,
        DateTimeOffset? processedAt,
        DateTimeOffset createdAt)
    {
        return new ImportRow(
            id,
            importJobId, entityType, source,
            externalId, rawPayload, resolvedAction,
            status, errorMessage, processedAt,
            createdAt);
    }

    /// <summary>
    /// Transitions <c>Pending → Resolving</c>. AllOrNothing mode only.
    /// </summary>
    public void MarkResolving()
    {
        if (Status != ImportRowStatus.Pending)
            throw new DomainException(ImportRowDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportRowStatus.Resolving)));

        Status = ImportRowStatus.Resolving;
    }

    /// <summary>
    /// Transitions <c>Resolving → Pending</c> and stores the serialized resolved action.
    /// Re-queues the row for the load phase.
    /// </summary>
    public void MarkResolved(string serializedAction)
    {
        if (Status != ImportRowStatus.Resolving)
            throw new DomainException(ImportRowDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportRowStatus.Pending)));
        if (string.IsNullOrWhiteSpace(serializedAction))
            throw new DomainException(ImportRowDomainErrors.ResolvedActionRequired);

        Status = ImportRowStatus.Pending;
        ResolvedAction = serializedAction;
    }

    /// <summary>
    /// Transitions <c>Pending → Processing</c>. No-op if already <c>Processing</c> or <c>Succeeded</c>
    /// (re-entrant worker safety).
    /// </summary>
    public void MarkProcessing()
    {
        if (Status is ImportRowStatus.Processing or ImportRowStatus.Succeeded)
            return;

        if (Status != ImportRowStatus.Pending)
            throw new DomainException(ImportRowDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportRowStatus.Processing)));

        Status = ImportRowStatus.Processing;
    }

    /// <summary>
    /// Transitions <c>Processing → Succeeded</c> and raises <see cref="ImportRowSucceeded"/>.
    /// </summary>
    public void MarkSucceeded(DateTimeOffset processedAt, TimeProvider timeProvider)
    {
        if (Status != ImportRowStatus.Processing)
            throw new DomainException(ImportRowDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportRowStatus.Succeeded)));

        Status = ImportRowStatus.Succeeded;
        ProcessedAt = processedAt;

        Raise(new ImportRowSucceeded(Id, ImportJobId, processedAt, timeProvider.GetUtcNow()));
    }

    /// <summary>
    /// Transitions <c>Processing → Failed</c> and raises <see cref="ImportRowFailed"/>.
    /// </summary>
    public void MarkFailed(string errorMessage, DateTimeOffset processedAt, TimeProvider timeProvider)
    {
        if (Status != ImportRowStatus.Processing)
            throw new DomainException(ImportRowDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportRowStatus.Failed)));

        Status = ImportRowStatus.Failed;
        ErrorMessage = errorMessage;
        ProcessedAt = processedAt;

        Raise(new ImportRowFailed(Id, ImportJobId, errorMessage, processedAt, timeProvider.GetUtcNow()));
    }

    /// <summary>
    /// Transitions <c>Failed → Pending</c> for retry. Clears error state and raises <see cref="ImportRowRetried"/>.
    /// </summary>
    public void ResetForRetry(TimeProvider timeProvider)
    {
        if (Status != ImportRowStatus.Failed)
            throw new DomainException(ImportRowDomainErrors.InvalidStatusTransition(Status.ToString(), nameof(ImportRowStatus.Pending)));

        Status = ImportRowStatus.Pending;
        ErrorMessage = null;
        ProcessedAt = null;
        ResolvedAction = null;

        Raise(new ImportRowRetried(Id, ImportJobId, timeProvider.GetUtcNow()));
    }
}
