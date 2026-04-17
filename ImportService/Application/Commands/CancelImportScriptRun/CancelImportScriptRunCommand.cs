using ImportService.Application.Abstractions.Messaging;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Commands.CancelImportScriptRun;

public record CancelImportScriptRunCommand(ImportScriptRunId RunId) : ICommand;
