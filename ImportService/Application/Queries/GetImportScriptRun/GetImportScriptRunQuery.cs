using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Queries.GetImportScriptRun;

public record GetImportScriptRunQuery(ImportScriptRunId RunId) : IQuery<ImportScriptRunDto>;
