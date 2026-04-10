using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Domain.ImportRow;

namespace ImportService.Application.Queries.GetPendingRowsBatch;

public class GetPendingRowsBatchQueryHandler(IImportRowRepository rowRepository)
    : IQueryHandler<GetPendingRowsBatchQuery, IReadOnlyList<ImportRow>>
{
    public async Task<ErrorOr<IReadOnlyList<ImportRow>>> HandleAsync(
        GetPendingRowsBatchQuery query,
        CancellationToken cancellationToken = default)
    {
        var rows = await rowRepository.GetPendingBatchAsync(query.BatchSize, cancellationToken);
        return ErrorOrFactory.From(rows);
    }
}
