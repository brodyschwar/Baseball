using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Commands.InvokeImportScript;

public record InvokeImportScriptCommand(
    string ScriptId,
    IReadOnlyDictionary<string, string> Parameters,
    ScriptRunConfiguration Configuration) : ICommand<ImportScriptRunId>;
