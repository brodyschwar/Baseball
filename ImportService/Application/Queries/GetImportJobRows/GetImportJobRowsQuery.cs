using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Queries.GetImportJobRows;

public record GetImportJobRowsQuery(
    ImportJobId ImportJobId,
    ImportRowStatus? Status,
    int Page,
    int PageSize) : IQuery<PagedResult<ImportRowDto>>;
