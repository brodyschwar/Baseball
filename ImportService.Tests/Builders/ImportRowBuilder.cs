using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using Microsoft.Extensions.Time.Testing;

namespace ImportService.Tests.Builders;

internal static class ImportRowBuilder
{
    private static readonly FakeTimeProvider DefaultClock =
        new(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));

    internal static ImportRow Pending(
        ImportJobId? jobId = null,
        string externalId = "NL",
        EntityType entityType = EntityType.League,
        ImportSource source = ImportSource.Retrosheet) =>
        ImportRow.Stage(
            jobId ?? ImportJobId.New(),
            entityType,
            source,
            externalId,
            """{"ExternalId":"NL","Name":"National League","Abbreviation":"NL"}""",
            DefaultClock);

    internal static ImportRow Processing(ImportJobId? jobId = null)
    {
        var row = Pending(jobId);
        row.MarkProcessing();
        row.ClearDomainEvents();
        return row;
    }

    internal static ImportRow Failed(ImportJobId? jobId = null)
    {
        var row = Processing(jobId);
        row.MarkFailed("gRPC error: NOT_FOUND", DateTimeOffset.UtcNow, DefaultClock);
        row.ClearDomainEvents();
        return row;
    }
}
