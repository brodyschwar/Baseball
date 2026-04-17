using ImportService.Domain.Enums;
using ImportService.Domain.ImportJob;
using Microsoft.Extensions.Time.Testing;

namespace ImportService.Tests.Builders;

internal static class ImportJobBuilder
{
    private static readonly FakeTimeProvider DefaultClock =
        new(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));

    /// <summary>Creates a Pending job with 3 rows.</summary>
    internal static ImportJob Pending(
        EntityType entityType = EntityType.League,
        ImportSource source = ImportSource.Retrosheet,
        int totalRows = 3,
        ConflictMode conflictMode = ConflictMode.SkipExisting,
        FailureMode failureMode = FailureMode.ContinueOnError,
        bool allOrNothing = false) =>
        ImportJob.Create("leagues.csv", entityType, source, totalRows, conflictMode, failureMode, allOrNothing, DefaultClock);

    /// <summary>Creates a Pending all-or-nothing job.</summary>
    internal static ImportJob AllOrNothingPending(
        EntityType entityType = EntityType.League,
        int totalRows = 3) =>
        ImportJob.Create("leagues.csv", entityType, ImportSource.Retrosheet, totalRows,
            ConflictMode.SkipExisting, FailureMode.ContinueOnError, allOrNothing: true, DefaultClock);

    /// <summary>Creates a job already in Processing status.</summary>
    internal static ImportJob Processing(int totalRows = 3)
    {
        var job = Pending(totalRows: totalRows);
        job.MarkProcessing();
        job.ClearDomainEvents();
        return job;
    }
}
