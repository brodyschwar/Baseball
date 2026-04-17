using ImportService.Application.Abstractions.Scripts;

namespace ImportService.Infrastructure.Scripts.Definitions.SlowCounterScript;

/// <summary>
/// Step 1 — announces item scope and seeds the bag with fake item IDs.
/// Does no real I/O; just exercises SetTotalAsync and PostMessageAsync.
/// </summary>
public sealed class PrepareItemsStep : IScriptStep<SlowCounterParameters>
{
    internal const string BagKey = "item_ids";

    public string Name => "PrepareItems";

    public async Task ExecuteAsync(ScriptExecutionContext<SlowCounterParameters> context, CancellationToken ct)
    {
        var count = context.Parameters.ItemCount;

        await context.Progress.PostMessageAsync(
            $"Preparing {count} fake item(s) with {context.Parameters.DelayMs} ms delay each.", ct);

        await context.Progress.SetTotalAsync(count, ct);

        var ids = Enumerable.Range(1, count).Select(i => $"item-{i:D4}").ToList();
        context.Bag.Set(BagKey, ids);

        await context.Progress.PostMessageAsync("Preparation complete. Handing off to ProcessItems.", ct);
    }
}
