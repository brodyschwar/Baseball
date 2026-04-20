using ImportService.Application.Abstractions.Scripts;

namespace ImportService.Infrastructure.Scripts.Definitions.SlowCounterScript;

/// <summary>
/// Step 2 — iterates over the item IDs written by <see cref="PrepareItemsStep"/>,
/// sleeping between each to simulate real work. Reports each item via the progress reporter,
/// and optionally fails every Nth item to exercise failure-mode handling.
/// </summary>
public sealed class ProcessItemsStep : IScriptStep<SlowCounterParameters>
{
    public string Name => "ProcessItems";

    public async Task ExecuteAsync(ScriptExecutionContext<SlowCounterParameters> context, CancellationToken ct)
    {
        if (!context.Bag.TryGet<List<string>>(PrepareItemsStep.BagKey, out var ids) || ids is null)
            throw new InvalidOperationException($"ScriptDataBag key '{PrepareItemsStep.BagKey}' was not set by the previous step.");

        var delayMs = context.Parameters.DelayMs;
        var failEvery = context.Parameters.FailEvery;

        for (var i = 0; i < ids.Count; i++)
        {
            ct.ThrowIfCancellationRequested();

            if (delayMs > 0)
                await Task.Delay(delayMs, ct);

            var failed = failEvery > 0 && (i + 1) % failEvery == 0;
            var errorMessage = failed ? $"Simulated failure for {ids[i]}" : null;

            await context.Progress.RecordItemAsync(!failed, ids[i], errorMessage, ct);

            if (failed)
                await context.Progress.PostMessageAsync($"Item {ids[i]} failed: {errorMessage}", ct);
        }
    }
}
