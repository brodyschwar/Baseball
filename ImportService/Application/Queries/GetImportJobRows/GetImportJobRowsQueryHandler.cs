using ErrorOr;
using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;

namespace ImportService.Application.Queries.GetImportJobRows;

public class GetImportJobRowsQueryHandler(IImportDbQueryContext db)
    : IQueryHandler<GetImportJobRowsQuery, PagedResult<ImportRowDto>>
{
    public async Task<ErrorOr<PagedResult<ImportRowDto>>> HandleAsync(
        GetImportJobRowsQuery query,
        CancellationToken cancellationToken = default)
    {
        var statusFilter = query.Status.HasValue ? query.Status.Value.ToString() : null;

        var (totalCount, items) = await db.GetJobRowsPagedAsync(
            query.ImportJobId.Value,
            statusFilter,
            query.Page,
            query.PageSize,
            cancellationToken);

        return new PagedResult<ImportRowDto>(items, totalCount, query.Page, query.PageSize);
    }
}
