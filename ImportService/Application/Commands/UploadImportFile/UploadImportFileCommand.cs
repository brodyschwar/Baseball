using ImportService.Application.Abstractions.Messaging;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Commands.UploadImportFile;

public record UploadImportFileCommand(
    string FileName,
    EntityType EntityType,
    ImportSource Source,
    Stream CsvStream,
    ConflictMode ConflictMode = ConflictMode.SkipExisting,
    FailureMode FailureMode = FailureMode.ContinueOnError,
    bool AllOrNothing = false) : ICommand<ImportJobId>;
