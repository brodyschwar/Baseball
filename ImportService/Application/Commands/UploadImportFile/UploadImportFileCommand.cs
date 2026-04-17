using ImportService.Application.Abstractions.Messaging;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Commands.UploadImportFile;

/// <param name="CsvStream">
/// The upload stream. The caller retains ownership and is responsible for disposing it
/// after this command returns. The handler does not close or dispose the stream.
/// </param>
public record UploadImportFileCommand(
    string FileName,
    EntityType EntityType,
    ImportSource Source,
    Stream CsvStream,
    ConflictMode ConflictMode = ConflictMode.SkipExisting,
    FailureMode FailureMode = FailureMode.ContinueOnError,
    bool AllOrNothing = false) : ICommand<ImportJobId>;
