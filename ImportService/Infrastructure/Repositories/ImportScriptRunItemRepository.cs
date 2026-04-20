using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Models;
using ImportService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImportService.Infrastructure.Repositories;

public sealed class ImportScriptRunItemRepository(ImportDbContext dbContext)
    : IImportScriptRunItemRepository
{
    public async Task<(int TotalCount, List<ImportScriptRunItemDto> Items)> GetPagedAsync(
        Guid runId,
        bool? succeeded,
        int? stepIndex,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var q = dbContext.ImportScriptRunItems
            .AsNoTracking()
            .Where(i => i.RunId == runId);

        if (succeeded.HasValue)
            q = q.Where(i => i.Succeeded == succeeded.Value);

        if (stepIndex.HasValue)
            q = q.Where(i => i.StepIndex == stepIndex.Value);

        var totalCount = await q.CountAsync(ct);

        var items = await q
            .OrderBy(i => i.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(i => new ImportScriptRunItemDto(
                i.Id,
                i.StepIndex,
                i.ExternalId,
                i.Succeeded,
                i.ErrorMessage,
                i.OccurredAt))
            .ToListAsync(ct);

        return (totalCount, items);
    }

    public async Task ClearAsync(Guid runId, bool? succeeded, CancellationToken ct)
    {
        var q = dbContext.ImportScriptRunItems.Where(i => i.RunId == runId);

        if (succeeded.HasValue)
            q = q.Where(i => i.Succeeded == succeeded.Value);

        await q.ExecuteDeleteAsync(ct);
    }
}
