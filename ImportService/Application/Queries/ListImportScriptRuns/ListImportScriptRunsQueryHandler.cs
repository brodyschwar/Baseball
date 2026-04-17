using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Models;
using ImportService.Application.Queries.GetImportScriptRun;

namespace ImportService.Application.Queries.ListImportScriptRuns;

public class ListImportScriptRunsQueryHandler(IImportScriptRunRepository runRepository)
    : IQueryHandler<ListImportScriptRunsQuery, PagedResult<ImportScriptRunDto>>
{
    public async Task<ErrorOr<PagedResult<ImportScriptRunDto>>> HandleAsync(
        ListImportScriptRunsQuery query,
        CancellationToken cancellationToken = default)
    {
        var items = await runRepository.GetPagedAsync(
            query.ScriptId, query.Status, query.Page, query.PageSize, cancellationToken);

        var total = await runRepository.CountAsync(
            query.ScriptId, query.Status, cancellationToken);

        var dtos = items.Select(GetImportScriptRunQueryHandler.MapToDto).ToList();

        return new PagedResult<ImportScriptRunDto>(dtos, total, query.Page, query.PageSize);
    }
}
