using ImportService.Application.Abstractions.Scripts;

namespace ImportService.Infrastructure.Scripts.Definitions.SlowCounterScript;

/// <summary>
/// Parameters for the slow-counter test script.
/// </summary>
public record SlowCounterParameters(
    /// <summary>Total number of fake items to process.</summary>
    int ItemCount,
    /// <summary>Milliseconds to sleep between each item in the process step.</summary>
    int DelayMs,
    /// <summary>If > 0, every Nth item is recorded as a failure. 0 = all succeed.</summary>
    int FailEvery) : ScriptParameters;
