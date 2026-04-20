using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Queries.GetImportScriptRunItems;

public record GetImportScriptRunItemsQuery(
    ImportScriptRunId RunId,
    bool? Succeeded,
    int? StepIndex,
    int Page,
    int PageSize) : IQuery<PagedResult<ImportScriptRunItemDto>>;
