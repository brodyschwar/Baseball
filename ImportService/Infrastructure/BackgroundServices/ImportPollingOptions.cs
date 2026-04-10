namespace ImportService.Infrastructure.BackgroundServices;

/// <summary>
/// Configures the <see cref="ImportPollingWorker"/> background service.
/// Bind from the <c>ImportPolling</c> configuration section.
/// </summary>
public sealed class ImportPollingOptions
{
    /// <summary>Seconds between poll cycles. Defaults to 5.</summary>
    public int PollingIntervalSeconds { get; init; } = 5;

    /// <summary>Maximum number of rows to process per cycle. Defaults to 50.</summary>
    public int BatchSize { get; init; } = 50;

    public TimeSpan PollingInterval => TimeSpan.FromSeconds(PollingIntervalSeconds);
}
