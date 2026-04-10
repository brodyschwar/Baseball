using ImportService.Application.Abstractions.Messaging;
using ImportService.Domain.ImportRow;

namespace ImportService.Application.Queries.GetPendingRowsBatch;

public record GetPendingRowsBatchQuery(int BatchSize) : IQuery<IReadOnlyList<ImportRow>>;
