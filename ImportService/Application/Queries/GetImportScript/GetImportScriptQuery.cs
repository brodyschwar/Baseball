using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;

namespace ImportService.Application.Queries.GetImportScript;

public record GetImportScriptQuery(string ScriptId) : IQuery<ImportScriptDto>;
