using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Scripts.Definitions.SlowCounterScript;

/// <summary>
/// Test-only script. Simulates a two-step import without touching any external service.
/// Useful for exercising SSE streaming, failure modes, and the script runner end-to-end.
/// </summary>
public sealed class SlowCounterScript : IImportScript<SlowCounterParameters>
{
    public string Id => "slow-counter";
    public string Name => "Slow Counter (Test)";
    public string Description => "Simulates a multi-step import with configurable item count, delay, and failure rate. No external calls — safe to run at any time.";

    public IReadOnlyList<EntityType> EntityTypes => [];
    public IReadOnlyList<ImportSource> SupportedSources => [];

    public IReadOnlyList<ParameterDescriptor> Parameters =>
    [
        new ParameterDescriptor("itemCount", ParameterType.Integer, Required: true,
            Description: "Number of fake items to process.",
            DefaultValue: "20"),

        new ParameterDescriptor("delayMs", ParameterType.Integer, Required: false,
            Description: "Milliseconds to sleep between each item. Use 0 for maximum speed.",
            DefaultValue: "200"),

        new ParameterDescriptor("failEvery", ParameterType.Integer, Required: false,
            Description: "If > 0, every Nth item is recorded as a failure. 0 = all succeed.",
            DefaultValue: "0"),
    ];

    public SlowCounterParameters ParseParameters(IReadOnlyDictionary<string, string> raw)
    {
        var itemCount = raw.TryGetValue("itemCount", out var ic) && int.TryParse(ic, out var n) ? n : 20;
        var delayMs   = raw.TryGetValue("delayMs",   out var dm) && int.TryParse(dm, out var d) ? d : 200;
        var failEvery = raw.TryGetValue("failEvery", out var fe) && int.TryParse(fe, out var f) ? f : 0;
        return new SlowCounterParameters(itemCount, delayMs, failEvery);
    }

    public IReadOnlyList<IScriptStep<SlowCounterParameters>> BuildTypedSteps(IServiceProvider scope) =>
    [
        new PrepareItemsStep(),
        new ProcessItemsStep(),
    ];
}
