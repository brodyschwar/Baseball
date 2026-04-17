namespace ImportService.Infrastructure.BackgroundServices;

/// <summary>
/// Configures the <see cref="ImportScriptRunner"/> background service.
/// Bind from the <c>ImportScriptRunner</c> configuration section.
/// </summary>
public sealed class ImportScriptRunnerOptions
{
    /// <summary>Seconds between poll cycles when no pending run is found. Defaults to 5.</summary>
    public int PollingIntervalSeconds { get; init; } = 5;

    public TimeSpan PollingInterval => TimeSpan.FromSeconds(PollingIntervalSeconds);

    /// <summary>Number of items recorded via <c>RecordItemAsync</c> before flushing counters to the database. Defaults to 50.</summary>
    public int FlushIntervalItems { get; init; } = 50;

    /// <summary>Seconds between database flushes regardless of item count. Defaults to 10.</summary>
    public int FlushIntervalSeconds { get; init; } = 10;

    public TimeSpan FlushInterval => TimeSpan.FromSeconds(FlushIntervalSeconds);
}
