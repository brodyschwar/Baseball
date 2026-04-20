using ImportService.Application.Abstractions.Messaging;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Commands.ClearScriptRunItems;

public record ClearScriptRunItemsCommand(
    ImportScriptRunId RunId,
    bool? Succeeded) : ICommand;
