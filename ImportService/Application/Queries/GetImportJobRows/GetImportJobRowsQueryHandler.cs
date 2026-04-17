using ErrorOr;
using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace ImportService.Application.Queries.GetImportJobRows;

public class GetImportJobRowsQueryHandler(IImportDbQueryContext db)
    : IQueryHandler<GetImportJobRowsQuery, PagedResult<ImportRowDto>>
{
    public async Task<ErrorOr<PagedResult<ImportRowDto>>> HandleAsync(
        GetImportJobRowsQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = db.ImportRows
            .Where(r => r.ImportJobId == query.ImportJobId.Value);

        if (query.Status.HasValue)
            // import_rows.status is stored as the enum member name (e.g. "Pending", "Succeeded").
            // Renaming any ImportRowStatus member must be accompanied by a data migration.
            q = q.Where(r => r.Status == query.Status.Value.ToString());

        var totalCount = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(r => r.ExternalId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ImportRowDto>(items, totalCount, query.Page, query.PageSize);
    }
}
