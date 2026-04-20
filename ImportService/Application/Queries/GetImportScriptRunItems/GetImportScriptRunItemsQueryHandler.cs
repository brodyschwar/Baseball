using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Errors;
using ImportService.Application.Models;

namespace ImportService.Application.Queries.GetImportScriptRunItems;

public class GetImportScriptRunItemsQueryHandler(
    IImportScriptRunRepository runRepository,
    IImportScriptRunItemRepository itemRepository)
    : IQueryHandler<GetImportScriptRunItemsQuery, PagedResult<ImportScriptRunItemDto>>
{
    public async Task<ErrorOr<PagedResult<ImportScriptRunItemDto>>> HandleAsync(
        GetImportScriptRunItemsQuery query,
        CancellationToken cancellationToken = default)
    {
        // Verify the run exists before querying items.
        var runResult = await runRepository.GetByIdAsync(query.RunId, cancellationToken);
        if (runResult.IsError) return runResult.Errors;

        var (totalCount, items) = await itemRepository.GetPagedAsync(
            query.RunId.Value,
            query.Succeeded,
            query.StepIndex,
            query.Page,
            query.PageSize,
            cancellationToken);

        return new PagedResult<ImportScriptRunItemDto>(items, totalCount, query.Page, query.PageSize);
    }
}
