namespace StadiumService.Infrastructure.BackgroundServices;

/// <summary>
/// Configures the <see cref="OutboxPollingPublisher"/> background service.
/// Bind from the <c>OutboxPolling</c> configuration section.
/// </summary>
public sealed class OutboxPollingOptions
{
    /// <summary>Seconds between poll cycles. Defaults to 5.</summary>
    public int PollingIntervalSeconds { get; init; } = 5;

    /// <summary>Maximum number of outbox rows to process per cycle. Defaults to 100.</summary>
    public int BatchSize { get; init; } = 100;

    public TimeSpan PollingInterval => TimeSpan.FromSeconds(PollingIntervalSeconds);
}
