using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;

namespace ImportService.Application.Queries.ListImportScripts;

public record ListImportScriptsQuery : IQuery<IReadOnlyList<ImportScriptDto>>;
