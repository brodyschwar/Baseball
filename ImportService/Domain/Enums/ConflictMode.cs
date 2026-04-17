namespace ImportService.Domain.Enums;

public enum ConflictMode
{
    /// <summary>
    /// No existence check. Issue the create command directly. Relies on the target service's
    /// own idempotency. Best for first-seed runs — zero extra round-trips.
    /// </summary>
    Blind,

    /// <summary>
    /// Call GetByExternalId first. If found, skip (count as succeeded). If not found, create.
    /// Default mode.
    /// </summary>
    SkipExisting,

    /// <summary>
    /// Call GetByExternalId first. If found, issue an update command. If not found, create.
    /// Only valid for entity types whose pipeline implements an update path.
    /// </summary>
    UpdateExisting,

    /// <summary>
    /// Call GetByExternalId first. If found, mark the item as failed. Forces manual review
    /// of duplicates before proceeding.
    /// </summary>
    FailOnConflict,
}
