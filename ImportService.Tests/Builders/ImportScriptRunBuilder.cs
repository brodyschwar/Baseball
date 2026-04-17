using ImportService.Domain.Enums;
using ImportService.Domain.ImportScriptRun;
using Microsoft.Extensions.Time.Testing;

namespace ImportService.Tests.Builders;

internal static class ImportScriptRunBuilder
{
    private static readonly FakeTimeProvider DefaultClock =
        new(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));

    /// <summary>Creates a Pending script run.</summary>
    internal static ImportScriptRun Pending(
        string scriptId = "mlb-stadiums",
        string scriptName = "MLB Stadiums",
        ConflictMode conflictMode = ConflictMode.SkipExisting,
        FailureMode failureMode = FailureMode.ContinueOnError) =>
        ImportScriptRun.Create(scriptId, scriptName, "{}", conflictMode, failureMode, DefaultClock);

    /// <summary>Creates a script run already in Running status.</summary>
    internal static ImportScriptRun Running(
        string scriptId = "mlb-stadiums",
        string scriptName = "MLB Stadiums")
    {
        var run = Pending(scriptId, scriptName);
        run.MarkStarted(DefaultClock);
        run.ClearDomainEvents();
        return run;
    }
}
