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
}
