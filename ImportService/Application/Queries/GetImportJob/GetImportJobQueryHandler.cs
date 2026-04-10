using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Models;

namespace ImportService.Application.Queries.GetImportJob;

public class GetImportJobQueryHandler(IImportJobRepository jobRepository)
    : IQueryHandler<GetImportJobQuery, ImportJobDto>
{
    public async Task<ErrorOr<ImportJobDto>> HandleAsync(
        GetImportJobQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await jobRepository.GetByIdAsync(query.ImportJobId, cancellationToken);
        if (result.IsError) return result.Errors;

        var job = result.Value;
        return new ImportJobDto(
            job.Id.Value,
            job.FileName,
            job.EntityType.ToString(),
            job.Source.ToString(),
            job.Status.ToString(),
            job.AllOrNothing,
            job.TotalRows,
            job.SucceededRows,
            job.FailedRows,
            job.CreatedAt,
            job.CompletedAt);
    }
}
