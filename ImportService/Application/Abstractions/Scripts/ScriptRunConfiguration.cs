using ImportService.Domain.Enums;

namespace ImportService.Application.Abstractions.Scripts;

public record ScriptRunConfiguration(
    ConflictMode ConflictMode = ConflictMode.SkipExisting,
    FailureMode FailureMode = FailureMode.ContinueOnError);
