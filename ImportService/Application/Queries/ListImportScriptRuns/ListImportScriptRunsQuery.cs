using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;

namespace ImportService.Application.Queries.ListImportScriptRuns;

public record ListImportScriptRunsQuery(
    string? ScriptId,
    string? Status,
    int Page,
    int PageSize) : IQuery<PagedResult<ImportScriptRunDto>>;
