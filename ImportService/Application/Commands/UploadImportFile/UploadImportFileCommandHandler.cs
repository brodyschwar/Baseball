using System.Text.Json;
using CsvHelper;
using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Parsing;
using ImportService.Application.Abstractions.Pipeline;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.RowDtos;
using ImportService.Domain.ImportJob;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Commands.UploadImportFile;

public class UploadImportFileCommandHandler(
    IImportJobRepository jobRepository,
    IImportRowRepository rowRepository,
    IUnitOfWork unitOfWork,
    ICsvParserFactory parserFactory,
    IImportPipelineDispatcher pipelineDispatcher,
    TimeProvider timeProvider)
    : ICommandHandler<UploadImportFileCommand, ImportJobId>
{
    public async Task<ErrorOr<ImportJobId>> HandleAsync(
        UploadImportFileCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!pipelineDispatcher.IsRegistered(command.EntityType))
            return Error.Validation(
                "Import.NoPipelineRegistered",
                $"No import pipeline is registered for entity type '{command.EntityType}'. " +
                "The file was not accepted.");

        if (!parserFactory.TryGetParser(command.EntityType, command.Source, out var parser))
            return Error.Validation(
                "Import.NoParserRegistered",
                $"No parser is registered for entity '{command.EntityType}' from source '{command.Source}'.");

        List<object> dtos;
        try
        {
            dtos = parser.Parse(command.CsvStream).ToList();
        }
        catch (CsvHelperException ex)
        {
            var row = ex.Context?.Parser?.Row;
            var detail = row is not null ? $"Row {row}: {ex.Message}" : ex.Message;
            return Error.Validation("Import.ParseError", detail);
        }

        if (dtos.Count == 0)
            return Error.Validation("Import.EmptyFile", "The CSV file contains no data rows.");

        var job = ImportJob.Create(
            command.FileName,
            command.EntityType,
            command.Source,
            totalRows: dtos.Count,
            command.ConflictMode,
            command.FailureMode,
            command.AllOrNothing,
            timeProvider);

        var addJobResult = await jobRepository.AddAsync(job, cancellationToken);
        if (addJobResult.IsError) return addJobResult.Errors;

        var rows = dtos.Select(dto => ImportRow.Stage(
            job.Id,
            command.EntityType,
            command.Source,
            externalId: GetExternalId(dto),
            rawPayload: JsonSerializer.Serialize(dto),
            timeProvider)).ToList();

        var addRowsResult = await rowRepository.AddRangeAsync(rows, cancellationToken);
        if (addRowsResult.IsError) return addRowsResult.Errors;

        var commitResult = await unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == IUnitOfWork.UniqueViolationCode))
                return Error.Conflict(
                    "Import.DuplicateExternalId",
                    "One or more rows share an external_id that already exists in this job.");

            return commitResult.Errors;
        }

        return job.Id;
    }

    private static string GetExternalId(object dto) =>
        dto is IHasExternalId hasId ? hasId.ExternalId : string.Empty;
}
